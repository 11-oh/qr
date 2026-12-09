using System.Net.Http.Json;
using System.Text.Json;

namespace QrCode.Tests.Cards;

/// <summary>Small helpers shared by the card API tests.</summary>
public static class CardTestKit
{
    public static MultipartFormDataContent Form(params (string Key, string Value)[] fields)
    {
        var f = new MultipartFormDataContent();
        foreach (var (k, v) in fields) f.Add(new StringContent(v), k);
        return f;
    }

    public static (string, string)[] Business(string name = "Jane Smith") =>
        [("kind", "business"), ("name", name), ("title", "Engineer"), ("phone", "(816) 555-0100"),
         ("email", "jane@example.com"), ("website", "example.com")];

    public static (string, string)[] Greeting(string kind = "birthday", string message = "Happy birthday!") =>
        [("kind", kind), ("message", message), ("toName", "Sam"), ("fromName", "Alex")];

    public record Created(string Id, string Url, string ManageToken);

    public static async Task<Created> CreateOk(HttpClient c, params (string, string)[] fields)
    {
        var r = await c.PostAsync("/api/cards", Form(fields));
        Assert.Equal(System.Net.HttpStatusCode.Created, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<Created>(new JsonSerializerOptions(JsonSerializerDefaults.Web)))!;
    }

    public static async Task<JsonElement> Json(HttpResponseMessage r) =>
        JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.Clone();

    public static async Task<string> ErrorText(HttpResponseMessage r) => (await Json(r)).GetProperty("error").GetString()!;
}

public static class ImageKit
{
    public static byte[] Png(int w, int h, SkiaSharp.SKColor? color = null)
    {
        using var bmp = new SkiaSharp.SKBitmap(w, h);
        bmp.Erase(color ?? new SkiaSharp.SKColor(200, 30, 30));
        using var img = SkiaSharp.SKImage.FromBitmap(bmp);
        return img.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100).ToArray();
    }

    public static byte[] Jpeg(int w, int h)
    {
        using var bmp = new SkiaSharp.SKBitmap(w, h);
        bmp.Erase(new SkiaSharp.SKColor(30, 30, 200));
        using var img = SkiaSharp.SKImage.FromBitmap(bmp);
        return img.Encode(SkiaSharp.SKEncodedImageFormat.Jpeg, 90).ToArray();
    }

    public static (int W, int H) Size(byte[] bytes)
    {
        using var bmp = SkiaSharp.SKBitmap.Decode(bytes);
        return (bmp.Width, bmp.Height);
    }

    public static MultipartFormDataContent WithFiles(IEnumerable<(string, string)> fields, params (string Field, string FileName, byte[] Bytes)[] files)
    {
        var f = CardTestKit.Form(fields.ToArray());
        foreach (var (field, name, bytes) in files) f.Add(new ByteArrayContent(bytes), field, name);
        return f;
    }
}
