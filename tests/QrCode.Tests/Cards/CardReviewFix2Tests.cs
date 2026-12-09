using System.Net;
using System.Text;
using static QrCode.Tests.Cards.CardTestKit;

namespace QrCode.Tests.Cards;

/// <summary>More fixes from the whole-branch review (minor findings and spec gaps).</summary>
public class CardReviewFix2Tests : IClassFixture<CardsFactory>
{
    private readonly HttpClient _c;
    public CardReviewFix2Tests(CardsFactory f) => _c = f.CreateClient();

    private static HttpRequestMessage Delete(string id, string token)
    {
        var req = new HttpRequestMessage(HttpMethod.Delete, $"/api/cards/{id}");
        req.Headers.Add("X-Manage-Token", token);
        return req;
    }

    [Fact]
    public async Task Simultaneous_deletes_give_one_204_and_otherwise_404_never_500()
    {
        var made = await CreateOk(_c, Greeting());
        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => _c.SendAsync(Delete(made.Id, made.ManageToken))));
        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.NoContent));
        Assert.All(results.Where(r => r.StatusCode != HttpStatusCode.NoContent), r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
    }

    [Fact]
    public async Task A_broken_report_upload_is_a_400_not_a_crash()
    {
        var made = await CreateOk(_c, Greeting());
        var r = await _c.PostAsync($"/api/cards/{made.Id}/report", new StringContent("garbage", Encoding.UTF8, "multipart/form-data"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Cross_origin_hosting_allows_delete_with_the_manage_token_header()
    {
        using var f = CardsFactory.With(("AllowedOrigins:0", "https://app.example"));
        var req = new HttpRequestMessage(HttpMethod.Options, "/api/cards/abcdefghijkl");
        req.Headers.Add("Origin", "https://app.example");
        req.Headers.Add("Access-Control-Request-Method", "DELETE");
        req.Headers.Add("Access-Control-Request-Headers", "x-manage-token");
        var r = await f.CreateClient().SendAsync(req);
        Assert.Contains("DELETE", string.Join(",", r.Headers.GetValues("Access-Control-Allow-Methods")));
        Assert.Contains("x-manage-token", string.Join(",", r.Headers.GetValues("Access-Control-Allow-Headers")), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Bidi_override_and_line_separator_characters_are_dropped()
    {
        var made = await CreateOk(_c, Business("Jane\u202Eevil\u2066x\u2028y"));
        var card = await Json(await _c.GetAsync($"/api/cards/{made.Id}"));
        Assert.Equal("Janeevilxy", card.GetProperty("name").GetString());
        Assert.DoesNotContain('\u202E', VCard.Build(new Card { Kind = "business", Name = "A\u202EB" }));
    }

    [Theory]
    [InlineData("a@b.com?cc=x%40evil.com")]
    [InlineData("a@b.com&bcc=x@evil.com")]
    [InlineData("a@b.com/path")]
    [InlineData("a%40b@evil.com.xx")]
    public async Task Emails_that_could_add_mailto_parameters_are_refused(string email)
    {
        var fields = Business().Where(f => f.Item1 != "email").Append(("email", email)).ToArray();
        Assert.Equal(HttpStatusCode.BadRequest, (await _c.PostAsync("/api/cards", Form(fields))).StatusCode);
    }

    [Fact]
    public void Vcard_has_a_structured_name_and_handles_one_word_names()
    {
        Assert.Contains("N:Smith;Jane;;;", VCard.Build(new Card { Kind = "business", Name = "Jane Smith" }).Split("\r\n"));
        Assert.Contains("N:Prince;;;;", VCard.Build(new Card { Kind = "business", Name = "Prince" }).Split("\r\n"));
        Assert.Contains(@"N:O\;Brien;Jane;;;", VCard.Build(new Card { Kind = "business", Name = "Jane O;Brien" }).Split("\r\n"));
    }

    [Fact]
    public async Task Vcard_content_type_declares_utf8()
    {
        var made = await CreateOk(_c, Business("Zoë"));
        var r = await _c.GetAsync($"/api/cards/{made.Id}/contact.vcf");
        Assert.Equal("utf-8", r.Content.Headers.ContentType?.CharSet);
        Assert.Contains("Zoë", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Hosting_must_set_PublicBaseUrl_to_a_real_address_outside_development()
    {
        using var unset = CardsFactory.InEnvironment("Production");
        Assert.ThrowsAny<Exception>(() => unset.CreateClient());

        using var local = CardsFactory.InEnvironment("Production", ("PublicBaseUrl", "http://localhost:4200"));
        Assert.ThrowsAny<Exception>(() => local.CreateClient());

        using var real = CardsFactory.InEnvironment("Production", ("PublicBaseUrl", "https://cards.example.com"));
        Assert.Equal(HttpStatusCode.NotFound, (await real.CreateClient().GetAsync("/api/cards/zzzzzzzzzzzz")).StatusCode);
    }

    [Fact]
    public async Task Qr_can_carry_the_cards_logo_in_the_middle_for_business_cards()
    {
        var r = await _c.PostAsync("/api/cards", ImageKit.WithFiles(Business(), ("logo", "l.png", ImageKit.Png(200, 200))));
        var id = (await Json(r)).GetProperty("id").GetString()!;
        var plain = await _c.GetByteArrayAsync($"/api/cards/{id}/qr?format=png&width=512");
        var withLogo = await _c.GetAsync($"/api/cards/{id}/qr?format=png&width=512&withLogo=true");
        Assert.Equal(HttpStatusCode.OK, withLogo.StatusCode);
        Assert.NotEqual(plain, await withLogo.Content.ReadAsByteArrayAsync());
        Assert.NotEqual("M", withLogo.Headers.GetValues("X-Qr-Ecc").Single()); // raised so the code still scans
        Assert.Equal(HttpStatusCode.OK, (await _c.GetAsync($"/api/cards/{id}/qr?format=svg&withLogo=true")).StatusCode);
    }

    [Fact]
    public async Task Asking_for_a_logo_when_the_card_has_none_gives_the_plain_qr()
    {
        var made = await CreateOk(_c, Business());
        var plain = await _c.GetByteArrayAsync($"/api/cards/{made.Id}/qr?format=png&width=512");
        Assert.Equal(plain, await _c.GetByteArrayAsync($"/api/cards/{made.Id}/qr?format=png&width=512&withLogo=true"));
    }
}
