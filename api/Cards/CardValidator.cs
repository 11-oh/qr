using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>What the form posts, before any checking.</summary>
public record CardInput(
    string? Kind, string? Name, string? Title, string? Phone, string? Email, string? Website,
    string? ToName, string? Message, string? FromName);

public static class CardValidator
{
    public const int MaxCodeUnitsPerCharacter = 8;
    public const int MaxName = 80, MaxTitle = 80, MaxEmail = 120, MaxWebsite = 200, MaxPhone = 30,
        MaxToFrom = 60, MaxMessage = 500;

    private static readonly Regex PhoneShape =
        new(@"^\+?[0-9 ().\-]+(\s*ext\.?\s*[0-9]+)?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex EmailShape =
        new(@"^[^@\s?&%/#]+@[^@\s?&%/#]+\.[^@\s?&%/#]{2,}$", RegexOptions.Compiled);
    private static readonly Regex AnyScheme =
        new(@"^[a-zA-Z][a-zA-Z0-9+.\-]*:", RegexOptions.Compiled);

    /// <summary>
    /// Trims and cleans every field and applies the rules from the design. Limits count characters as a
    /// person sees them (text elements), so one emoji is one character, not two.
    /// Returns the cleaned input, or a plain-language error that names the field.
    /// </summary>
    public static (CardInput? Clean, string? Error) Validate(CardInput raw)
    {
        var kind = (raw.Kind ?? "").Trim().ToLowerInvariant();
        if (!CardKinds.All.Contains(kind))
            return (null, "'kind' must be one of: " + string.Join(", ", CardKinds.All) + ".");

        string? error = null;
        string Field(string name, string? value, int max, bool multiline = false)
        {
            var clean = CleanText(value, multiline);
            // Also cap raw size: combining marks make a huge string count as few "characters".
            if (Length(clean) > max || clean.Length > max * MaxCodeUnitsPerCharacter) error ??= $"'{name}' must be {max} characters or fewer.";
            return clean;
        }

        if (CardKinds.IsGreeting(kind))
        {
            var to = Field("toName", raw.ToName, MaxToFrom);
            var message = Field("message", raw.Message, MaxMessage, multiline: true);
            var from = Field("fromName", raw.FromName, MaxToFrom);
            if (error is not null) return (null, error);
            if (message.Length == 0) return (null, "'message' is required.");
            return (new CardInput(kind, "", "", "", "", "", to, message, from), null);
        }

        var name = Field("name", raw.Name, MaxName);
        var title = Field("title", raw.Title, MaxTitle);
        var phone = Field("phone", raw.Phone, MaxPhone);
        var email = Field("email", raw.Email, MaxEmail);
        var website = CleanText(raw.Website, false);
        if (error is not null) return (null, error);
        if (name.Length == 0) return (null, "'name' is required.");

        if (phone.Length > 0 && (!PhoneShape.IsMatch(phone) || !phone.Any(char.IsDigit)))
            return (null, "'phone' may only contain digits, spaces and + - ( ) . (and 'ext' for an extension).");
        if (email.Length > 0 && !EmailShape.IsMatch(email))
            return (null, "'email' must look like name@example.com.");
        if (website.Length > 0)
        {
            var normalised = NormaliseWebsite(website);
            if (normalised is null) return (null, "'website' must be a web address starting with http:// or https://.");
            if (Length(normalised) > MaxWebsite || normalised.Length > MaxWebsite * MaxCodeUnitsPerCharacter) return (null, $"'website' must be {MaxWebsite} characters or fewer.");
            website = normalised;
        }

        return (new CardInput(kind, name, title, phone, email, website, "", "", ""), null);
    }

    /// <summary>Only http and https web addresses are allowed; anything else (javascript:, data:, //host) is refused.</summary>
    private static string? NormaliseWebsite(string site)
    {
        if (site.StartsWith("//") || site.Any(char.IsWhiteSpace)) return null;
        var candidate = site;
        if (site.Contains("://"))
        {
            if (!site.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !site.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return null;
        }
        else if (AnyScheme.IsMatch(site) && !Regex.IsMatch(site, @"^[^/:]+:\d+(/|$)"))
        {
            return null; // "javascript:alert(1)", "data:..." and friends
        }
        else
        {
            candidate = "https://" + site;
        }

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri)) return null;
        if (uri.Scheme is not ("http" or "https") || uri.Host.Length == 0 || !uri.Host.Contains('.')) return null;
        return candidate;
    }

    /// <summary>Trims, normalises line breaks and drops control characters (newlines kept only when asked).</summary>
    private static string CleanText(string? value, bool multiline)
    {
        if (string.IsNullOrEmpty(value)) return "";
        var sb = new StringBuilder(value.Length);
        var text = value.Replace("\r\n", "\n").Replace('\r', '\n');
        foreach (var ch in text)
        {
            if (ch == '\n') { if (multiline) sb.Append(ch); else sb.Append(' '); continue; }
            if (IsHidden(ch)) continue;
            sb.Append(ch);
        }
        return sb.ToString().Trim();
    }

    /// <summary>Control characters, bidirectional overrides/isolates and line/paragraph separators: never kept in a card.</summary>
    public static bool IsHidden(char ch)
    {
        int c = ch;
        return char.IsControl(ch) || c is >= 0x202A and <= 0x202E || c is >= 0x2066 and <= 0x2069 || c is 0x2028 or 0x2029;
    }

    private static int Length(string s) => new StringInfo(s).LengthInTextElements;
}
