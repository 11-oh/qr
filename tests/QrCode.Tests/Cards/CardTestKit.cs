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
