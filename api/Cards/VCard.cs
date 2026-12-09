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
        Line("TITLE", card.Title);
        Line("TEL", card.Phone);
        Line("EMAIL", card.Email);
        Line("URL", card.Website);
        sb.Append("END:VCARD\r\n");
        return sb.ToString();
    }

    /// <summary>Drops CR/LF and control characters (so a value can never start a new line) and escapes \ ; ,.</summary>
    private static string Escape(string value)
    {
        var sb = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            if (char.IsControl(ch)) { if (ch is '\r' or '\n') sb.Append(' '); continue; }
            if (ch is '\\' or ';' or ',') sb.Append('\\');
            sb.Append(ch);
        }
        return sb.ToString().Trim();
    }
}
