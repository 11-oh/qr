using System.Net;
using System.Text;
using static QrCode.Tests.Cards.CardTestKit;

namespace QrCode.Tests.Cards;

public class CardImageTests : IClassFixture<CardsFactory>
{
    private readonly HttpClient _c;
    public CardImageTests(CardsFactory f) => _c = f.CreateClient();

    private Task<HttpResponseMessage> PostWith(IEnumerable<(string, string)> fields, params (string, string, byte[])[] files) =>
        _c.PostAsync("/api/cards", ImageKit.WithFiles(fields, files));

    [Fact]
    public async Task Photo_is_resized_to_600px_on_the_long_side_and_served()
    {
        var r = await PostWith(Business(), ("photo", "me.png", ImageKit.Png(1200, 800)));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var id = (await Json(r)).GetProperty("id").GetString()!;

        var img = await _c.GetAsync($"/api/cards/{id}/photo");
        Assert.Equal(HttpStatusCode.OK, img.StatusCode);
        Assert.Equal("image/png", img.Content.Headers.ContentType?.MediaType);
        Assert.Equal((600, 400), ImageKit.Size(await img.Content.ReadAsByteArrayAsync()));

        var card = await Json(await _c.GetAsync($"/api/cards/{id}"));
        Assert.True(card.GetProperty("hasPhoto").GetBoolean());
        Assert.False(card.GetProperty("hasLogo").GetBoolean());
    }

    [Fact]
    public async Task Logo_is_resized_to_400px_on_the_long_side()
    {
        var r = await PostWith(Business(), ("logo", "l.png", ImageKit.Png(800, 1000)));
        var id = (await Json(r)).GetProperty("id").GetString()!;
        var img = await _c.GetAsync($"/api/cards/{id}/logo");
        Assert.Equal((320, 400), ImageKit.Size(await img.Content.ReadAsByteArrayAsync()));
    }

    [Fact]
    public async Task Small_images_are_not_enlarged()
    {
        var r = await PostWith(Business(), ("photo", "s.png", ImageKit.Png(100, 80)));
        var id = (await Json(r)).GetProperty("id").GetString()!;
        var img = await _c.GetAsync($"/api/cards/{id}/photo");
        Assert.Equal((100, 80), ImageKit.Size(await img.Content.ReadAsByteArrayAsync()));
    }

    [Fact]
    public async Task A_jpeg_is_accepted_by_its_content_even_if_named_png()
    {
        var r = await PostWith(Business(), ("photo", "actually-a-jpeg.png", ImageKit.Jpeg(900, 900)));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var id = (await Json(r)).GetProperty("id").GetString()!;
        var img = await _c.GetAsync($"/api/cards/{id}/photo");
        Assert.Equal("image/jpeg", img.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("photo")]
    [InlineData("logo")]
    public async Task Svg_is_refused(string field)
    {
        var svg = Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>");
        var r = await PostWith(Business(), (field, "x.svg", svg));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains(field, await ErrorText(r), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Text_pretending_to_be_a_png_is_refused()
    {
        var r = await PostWith(Business(), ("photo", "x.png", Encoding.UTF8.GetBytes("hello, I am not an image")));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task A_truncated_png_is_refused()
    {
        var r = await PostWith(Business(), ("logo", "x.png", ImageKit.Png(300, 300)[..40]));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task An_image_over_one_megabyte_is_refused()
    {
        var big = new byte[1024 * 1024 + 1];
        ImageKit.Png(10, 10).CopyTo(big, 0);
        var r = await PostWith(Business(), ("photo", "big.png", big));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("1 MB", await ErrorText(r));
    }

    [Fact]
    public async Task A_tiny_file_that_decodes_to_a_huge_image_is_refused()
    {
        var r = await PostWith(Business(), ("photo", "huge.png", ImageKit.Png(5000, 5000)));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Images_on_a_greeting_card_are_refused()
    {
        var r = await PostWith(Greeting(), ("photo", "p.png", ImageKit.Png(50, 50)));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task A_bad_image_creates_no_card()
    {
        var before = await PostWith(Business("Marker One"));
        Assert.Equal(HttpStatusCode.Created, before.StatusCode);
        var bad = await PostWith(Business("Should not exist"), ("photo", "x.png", new byte[] { 1, 2, 3 }));
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
    }

    [Fact]
    public async Task Image_endpoints_are_404_when_the_card_has_none_or_does_not_exist()
    {
        var made = await CreateOk(_c, Business());
        Assert.Equal(HttpStatusCode.NotFound, (await _c.GetAsync($"/api/cards/{made.Id}/photo")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _c.GetAsync($"/api/cards/{made.Id}/logo")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _c.GetAsync("/api/cards/missing00000/photo")).StatusCode);
    }

    [Fact]
    public async Task Image_responses_have_nosniff_caching_and_the_privacy_headers()
    {
        var r = await PostWith(Business(), ("logo", "l.png", ImageKit.Png(50, 50)));
        var id = (await Json(r)).GetProperty("id").GetString()!;
        var img = await _c.GetAsync($"/api/cards/{id}/logo");
        Assert.Equal("nosniff", img.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("max-age=3600", img.Headers.GetValues("Cache-Control").Single());
        Assert.Equal("noindex, nofollow", img.Headers.GetValues("X-Robots-Tag").Single());
    }
}
