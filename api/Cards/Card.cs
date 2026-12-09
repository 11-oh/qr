/// <summary>The five card templates the API accepts.</summary>
public static class CardKinds
{
    public static readonly string[] All = ["business", "birthday", "anniversary", "getwell", "congrats"];

    public static bool IsGreeting(string kind) => kind is "birthday" or "anniversary" or "getwell" or "congrats";
}

/// <summary>A published card. Unused fields stay empty (business uses the contact fields, greeting cards the message fields).</summary>
public class Card
{
    public string Id { get; set; } = "";
    public string Kind { get; set; } = "";

    public string Name { get; set; } = "";
    public string Title { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Website { get; set; } = "";

    public string ToName { get; set; } = "";
    public string Message { get; set; } = "";
    public string FromName { get; set; } = "";

    public byte[]? PhotoBytes { get; set; }
    public string? PhotoType { get; set; }
    public byte[]? LogoBytes { get; set; }
    public string? LogoType { get; set; }

    /// <summary>SHA-256 of the manage token. The token itself is never stored.</summary>
    public byte[] ManageTokenHash { get; set; } = [];

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>A "report this card" submission, kept for later review.</summary>
public class CardReport
{
    public int Id { get; set; }
    public string CardId { get; set; } = "";
    public string Reason { get; set; } = "";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
