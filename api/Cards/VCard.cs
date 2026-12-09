using System.Text;

/// <summary>Builds a vCard 3.0 contact for a business card.</summary>
public static class VCard
{
    public static string Build(Card card)
    {
        var sb = new StringBuilder();
        void Line(string name, string value)
        {
            if (value.Length > 0) sb.Append(name).Append(':').Append(Escape(value)).Append("\r\n");
        }
        sb.Append("BEGIN:VCARD\r\nVERSION:3.0\r\n");
        Line("FN", card.Name);
        if (card.Name.Length > 0) sb.Append("N:").Append(StructuredName(card.Name)).Append("\r\n");
        Line("TITLE", card.Title);
        Line("TEL", card.Phone);
        Line("EMAIL", card.Email);
        Line("URL", card.Website);
        sb.Append("END:VCARD\r\n");
        return sb.ToString();
    }

    /// <summary>vCard 3.0 requires N (Family;Given;;;). The last word is taken as the family name.</summary>
    private static string StructuredName(string name)
    {
        var t = name.Trim();
        var i = t.LastIndexOf(' ');
        var (given, family) = i < 0 ? ("", t) : (t[..i].Trim(), t[(i + 1)..]);
        return Escape(family) + ";" + Escape(given) + ";;;";
    }

    /// <summary>Drops CR/LF and control characters (so a value can never start a new line) and escapes \ ; ,.</summary>
    private static string Escape(string value)
    {
        var sb = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            if (CardValidator.IsHidden(ch)) { if (ch is '\r' or '\n') sb.Append(' '); continue; }
            if (ch is '\\' or ';' or ',') sb.Append('\\');
            sb.Append(ch);
        }
        return sb.ToString().Trim();
    }
}
