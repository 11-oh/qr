using System.Net;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using static QrCode.Tests.Cards.CardTestKit;

namespace QrCode.Tests.Cards;

/// <summary>Fixes from the whole-branch review.</summary>
public class CardReviewFixTests : IClassFixture<CardsFactory>
{
    private readonly CardsFactory _f;
    private readonly HttpClient _c;
    public CardReviewFixTests(CardsFactory f) { _f = f; _c = f.CreateClient(); }

    [Fact]
    public async Task Combining_marks_cannot_smuggle_a_huge_field_past_the_character_limit()
    {
        var zalgo = "a" + new string('\u0301', 5000); // one "character" to a person, 5001 code units
        var r = await _c.PostAsync("/api/cards", Form(Greeting(message: zalgo)));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("message", await ErrorText(r), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Ordinary_accents_and_emoji_still_fit_the_limit()
    {
        var text = string.Concat(Enumerable.Repeat("e\u0301", 400)); // 400 characters, 800 code units
        Assert.Equal(HttpStatusCode.Created, (await _c.PostAsync("/api/cards", Form(Greeting(message: text)))).StatusCode);
    }

    private long? LimitFor(string method, Func<string, bool> routeMatches)
    {
        var endpoint = _f.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Single(e => routeMatches(e.RoutePattern.RawText ?? "") &&
                         e.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods.Contains(method));
        return endpoint.Metadata.GetMetadata<IRequestSizeLimitMetadata>()?.MaxRequestBodySize;
    }

    [Fact]
    public void Create_and_report_have_request_size_limits()
    {
        var create = LimitFor("POST", r => r.TrimEnd('/') == "/api/cards");
        var report = LimitFor("POST", r => r.Contains("report"));
        Assert.InRange(create ?? long.MaxValue, 2_100_000, 3_000_000); // two 1 MB images plus text
        Assert.InRange(report ?? long.MaxValue, 1, 16 * 1024);
    }

    [Fact]
    public async Task Image_responses_are_not_cached_so_a_deleted_photo_does_not_linger()
    {
        var r = await _c.PostAsync("/api/cards", ImageKit.WithFiles(Business(), ("photo", "p.png", ImageKit.Png(40, 40))));
        var id = (await Json(r)).GetProperty("id").GetString()!;
        var cache = (await _c.GetAsync($"/api/cards/{id}/photo")).Headers.GetValues("Cache-Control").Single();
        Assert.Contains("private", cache);
        Assert.Contains("no-cache", cache);
        Assert.DoesNotContain("public", cache);
    }

    [Fact]
    public void Rate_limit_key_groups_an_ipv6_64_and_unwraps_mapped_ipv4()
    {
        string K(string ip) => ClientAddress.Key(IPAddress.Parse(ip));
        Assert.Equal(K("2001:db8:1:2::1"), K("2001:db8:1:2:ffff:ffff:ffff:ffff"));
        Assert.NotEqual(K("2001:db8:1:2::1"), K("2001:db8:1:3::1"));
        Assert.Equal(K("203.0.113.9"), K("::ffff:203.0.113.9"));
        Assert.NotEqual(K("203.0.113.9"), K("203.0.113.10"));
        Assert.Equal("unknown", ClientAddress.Key(null));
    }

    private static byte[] WithExifOrientation(byte[] jpeg, ushort orientation)
    {
        byte[] app1 =
        [
            0xFF, 0xE1, 0x00, 0x22,
            (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0, 0,
            (byte)'M', (byte)'M', 0x00, 0x2A, 0, 0, 0, 8,
            0x00, 0x01,
            0x01, 0x12, 0x00, 0x03, 0, 0, 0, 1, (byte)(orientation >> 8), (byte)orientation, 0, 0,
            0, 0, 0, 0
        ];
        return [.. jpeg[..2], .. app1, .. jpeg[2..]];
    }

    [Theory]
    [InlineData(1, 400, 200)]
    [InlineData(6, 200, 400)]
    [InlineData(8, 200, 400)]
    [InlineData(3, 400, 200)]
    public async Task Photos_taken_sideways_are_turned_upright(int orientation, int expectedW, int expectedH)
    {
        var jpeg = WithExifOrientation(ImageKit.Jpeg(400, 200), (ushort)orientation);
        var r = await _c.PostAsync("/api/cards", ImageKit.WithFiles(Business(), ("photo", "p.jpg", jpeg)));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var id = (await Json(r)).GetProperty("id").GetString()!;
        var stored = await _c.GetByteArrayAsync($"/api/cards/{id}/photo");
        Assert.Equal((expectedW, expectedH), ImageKit.Size(stored));
    }
}
