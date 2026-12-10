using System.Net;
using System.Net.Http.Json;
using QrCode.Tests.Cards;

namespace QrCode.Tests;

public class FeatureSwitchTests
{
    private sealed record Features(bool Ecards);

    private static CardsFactory Live(params (string, string)[] extra) =>
        CardsFactory.InEnvironment("Production", [("PublicBaseUrl", "https://qr.example.com"), .. extra]);

    [Fact]
    public async Task Ecards_are_off_on_a_live_site_unless_switched_on()
    {
        using var app = Live();
        var client = app.CreateClient();

        Assert.False((await client.GetFromJsonAsync<Features>("/api/features"))!.Ecards);
        var create = await client.PostAsync("/api/cards", new MultipartFormDataContent { { new StringContent("contact"), "kind" } });
        Assert.Contains(create.StatusCode, new[] { HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed });
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/cards/abcdefghijkl")).StatusCode);
    }

    [Fact]
    public async Task Ecards_can_be_switched_on()
    {
        using var app = Live(("Cards:Enabled", "true"));

        Assert.True((await app.CreateClient().GetFromJsonAsync<Features>("/api/features"))!.Ecards);
    }

    [Fact]
    public async Task Making_qr_codes_is_limited_per_address()
    {
        using var app = CardsFactory.With(("RateLimits:QrPerHour", "2"));
        var client = app.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/qr?text=one")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/qr?text=two")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.GetAsync("/api/qr?text=three")).StatusCode);
    }
}
