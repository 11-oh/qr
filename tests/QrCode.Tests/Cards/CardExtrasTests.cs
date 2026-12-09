using System.Net;
using static QrCode.Tests.Cards.CardTestKit;

namespace QrCode.Tests.Cards;

public class CardExtrasTests : IClassFixture<CardsFactory>
{
    private readonly HttpClient _c;
    public CardExtrasTests(CardsFactory f) => _c = f.CreateClient();

    private static Card Biz(string name = "Jane Smith") => new()
    {
        Id = "abcdefghijkl", Kind = "business", Name = name, Title = "Engineer",
        Phone = "(816) 555-0100", Email = "jane@example.com", Website = "https://example.com"
    };

    [Fact]
    public void Vcard_has_the_expected_lines()
    {
        var lines = VCard.Build(Biz()).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("BEGIN:VCARD", lines[0]);
        Assert.Contains("VERSION:3.0", lines);
        Assert.Contains("FN:Jane Smith", lines);
        Assert.Contains("TITLE:Engineer", lines);
        Assert.Contains("TEL:(816) 555-0100", lines);
        Assert.Contains("EMAIL:jane@example.com", lines);
        Assert.Contains("URL:https://example.com", lines);
        Assert.Equal("END:VCARD", lines[^1]);
    }

    [Fact]
    public void Vcard_name_with_newline_cannot_add_lines()
    {
        var text = VCard.Build(Biz("A\r\nTEL:999"));
        var lines = text.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Single(lines, l => l.StartsWith("FN"));
        Assert.Single(lines, l => l.StartsWith("TEL"));
        Assert.DoesNotContain("TEL:999", lines);
    }

    [Fact]
    public void Vcard_escapes_commas_and_semicolons()
    {
        var text = VCard.Build(Biz("Smith, Jane; Jr\\"));
        Assert.Contains(@"FN:Smith\, Jane\; Jr\\", text);
    }

    [Fact]
    public async Task Vcard_is_served_for_business_cards_as_an_attachment()
    {
        var made = await CreateOk(_c, Business());
        var r = await _c.GetAsync($"/api/cards/{made.Id}/contact.vcf");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("text/vcard", r.Content.Headers.ContentType?.MediaType);
        Assert.Contains("contact.vcf", r.Content.Headers.ContentDisposition?.ToString());
        Assert.Contains("FN:Jane Smith", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Vcard_is_404_for_greeting_cards_and_unknown_ids()
    {
        var g = await CreateOk(_c, Greeting());
        Assert.Equal(HttpStatusCode.NotFound, (await _c.GetAsync($"/api/cards/{g.Id}/contact.vcf")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _c.GetAsync("/api/cards/zzzzzzzzzzzz/contact.vcf")).StatusCode);
    }

    [Fact]
    public async Task Qr_endpoint_encodes_the_card_url()
    {
        var made = await CreateOk(_c, Greeting());
        var viaCard = await _c.GetByteArrayAsync($"/api/cards/{made.Id}/qr?format=png&width=512");
        var direct = await _c.GetByteArrayAsync($"/api/qr?text={Uri.EscapeDataString("http://localhost:4200/c/" + made.Id)}&format=png&width=512");
        Assert.Equal(direct, viaCard);
    }

    [Fact]
    public async Task Qr_endpoint_only_accepts_a_real_card_id()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _c.GetAsync("/api/cards/zzzzzzzzzzzz/qr")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _c.GetAsync("/api/cards/not-an-id/qr")).StatusCode);
    }

    [Fact]
    public async Task Qr_endpoint_honours_width_and_format()
    {
        var made = await CreateOk(_c, Business());
        var png = await _c.GetAsync($"/api/cards/{made.Id}/qr?format=png&width=1024");
        Assert.Equal("image/png", png.Content.Headers.ContentType?.MediaType);
        var plain = await _c.GetAsync($"/api/qr?text={Uri.EscapeDataString("http://localhost:4200/c/" + made.Id)}&format=png&width=1024");
        Assert.Equal(plain.Headers.GetValues("X-Qr-Width").Single(), png.Headers.GetValues("X-Qr-Width").Single());
        Assert.InRange(int.Parse(png.Headers.GetValues("X-Qr-Width").Single()), 900, 1100);
        var svg = await _c.GetAsync($"/api/cards/{made.Id}/qr?format=svg");
        Assert.Equal("image/svg+xml", svg.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.BadRequest, (await _c.GetAsync($"/api/cards/{made.Id}/qr?format=gif")).StatusCode);
    }
}
