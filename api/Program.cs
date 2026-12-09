using System.Text.RegularExpressions;
using QRCoder;

var builder = WebApplication.CreateBuilder(args);

// The Angular dev server proxies /api to this app, so CORS is only needed
// if the front end is hosted on a different origin.
var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
{
    if (allowedOrigins.Length > 0)
        p.WithOrigins(allowedOrigins).WithMethods("GET");
}));

var app = builder.Build();

app.UseCors();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

// GET /api/qr?text=...&format=png|svg&size=10&dark=000000&light=ffffff&ecc=M&download=true
app.MapGet("/api/qr", (
    string? text,
    string? format,
    int? size,
    string? dark,
    string? light,
    string? ecc,
    bool? download) =>
{
    const int MaxTextLength = 1500;

    if (string.IsNullOrWhiteSpace(text))
        return Results.BadRequest(new { error = "Query parameter 'text' is required." });
    if (text.Length > MaxTextLength)
        return Results.BadRequest(new { error = $"'text' must be {MaxTextLength} characters or fewer." });

    var fmt = (format ?? "png").ToLowerInvariant();
    if (fmt is not ("png" or "svg"))
        return Results.BadRequest(new { error = "'format' must be 'png' or 'svg'." });

    var pixelsPerModule = size ?? 10;
    if (pixelsPerModule is < 2 or > 40)
        return Results.BadRequest(new { error = "'size' must be between 2 and 40." });

    var darkHex = NormalizeHex(dark, "000000");
    var lightHex = NormalizeHex(light, "FFFFFF");
    if (darkHex is null || lightHex is null)
        return Results.BadRequest(new { error = "'dark' and 'light' must be 6-digit hex colors, e.g. 1a2b3c." });

    var level = (ecc ?? "M").ToUpperInvariant() switch
    {
        "L" => QRCodeGenerator.ECCLevel.L,
        "M" => QRCodeGenerator.ECCLevel.M,
        "Q" => QRCodeGenerator.ECCLevel.Q,
        "H" => QRCodeGenerator.ECCLevel.H,
        _ => (QRCodeGenerator.ECCLevel?)null
    };
    if (level is null)
        return Results.BadRequest(new { error = "'ecc' must be one of L, M, Q, H." });

    QRCodeData data;
    try
    {
        using var generator = new QRCodeGenerator();
        data = generator.CreateQrCode(text, level.Value);
    }
    catch (Exception ex) when (ex is QRCoder.Exceptions.DataTooLongException)
    {
        return Results.BadRequest(new { error = "That text is too long to fit in a QR code at this error-correction level." });
    }

    var fileName = download == true ? $"qr-code.{fmt}" : null;

    if (fmt == "svg")
    {
        var svg = new SvgQRCode(data).GetGraphic(pixelsPerModule, $"#{darkHex}", $"#{lightHex}", drawQuietZones: true);
        return Results.File(System.Text.Encoding.UTF8.GetBytes(svg), "image/svg+xml", fileName);
    }

    var png = new PngByteQRCode(data).GetGraphic(
        pixelsPerModule,
        ToRgba(darkHex),
        ToRgba(lightHex),
        drawQuietZones: true);
    return Results.File(png, "image/png", fileName);
});

app.Run();

static string? NormalizeHex(string? value, string fallback)
{
    if (string.IsNullOrWhiteSpace(value)) return fallback;
    var v = value.TrimStart('#');
    return Regex.IsMatch(v, "^[0-9a-fA-F]{6}$") ? v.ToUpperInvariant() : null;
}

static byte[] ToRgba(string hex) =>
    [Convert.ToByte(hex[..2], 16), Convert.ToByte(hex[2..4], 16), Convert.ToByte(hex[4..6], 16), 255];

public partial class Program { }
