using System.Net;
using static QrCode.Tests.Cards.CardTestKit;

namespace QrCode.Tests.Cards;

public class CardCreateTests : IClassFixture<CardsFactory>
{
    private readonly HttpClient _c;
    public CardCreateTests(CardsFactory f) => _c = f.CreateClient();

    private Task<HttpResponseMessage> Post(params (string, string)[] fields) => _c.PostAsync("/api/cards", Form(fields));

    [Fact]
    public async Task Business_card_requires_a_name()
    {
        var r = await Post(("kind", "business"), ("title", "Engineer"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("name", await ErrorText(r), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Greeting_card_requires_a_message()
    {
        var r = await Post(("kind", "birthday"), ("toName", "Sam"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("message", await ErrorText(r), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("")]
    [InlineData("postcard")]
    public async Task Unknown_kind_is_refused(string kind)
    {
        var r = await Post(("kind", kind), ("name", "x"), ("message", "x"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Theory]
    [InlineData("name", 81)]
    [InlineData("title", 81)]
    [InlineData("email", 121)]
    [InlineData("website", 201)]
    [InlineData("phone", 31)]
    public async Task Business_fields_over_their_limit_are_refused(string field, int length)
    {
        var value = field switch
        {
            "email" => new string('a', length - 12) + "@example.com",
            "website" => "https://e.com/" + new string('a', length - 14),
            "phone" => new string('1', length),
            _ => new string('a', length)
        };
        var fields = Business().Where(f => f.Item1 != field).Append((field, value)).ToArray();
        var r = await Post(fields);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains(field, await ErrorText(r), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("message", 501)]
    [InlineData("toName", 61)]
    [InlineData("fromName", 61)]
    public async Task Greeting_fields_over_their_limit_are_refused(string field, int length)
    {
        var fields = Greeting().Where(f => f.Item1 != field).Append((field, new string('a', length))).ToArray();
        var r = await Post(fields);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains(field, await ErrorText(r), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Fields_at_their_limit_are_accepted()
    {
        var r = await Post(Greeting(message: new string('a', 500)));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
    }

    [Fact]
    public async Task Website_without_a_scheme_gets_https()
    {
        var made = await CreateOk(_c, Business());
        var card = await Json(await _c.GetAsync($"/api/cards/{made.Id}"));
        Assert.Equal("https://example.com", card.GetProperty("website").GetString());
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("JaVaScRiPt:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("//evil.example")]
    [InlineData("ftp://example.com")]
    [InlineData("https://")]
    [InlineData("not a url")]
    public async Task Unsafe_or_invalid_websites_are_refused(string site)
    {
        var fields = Business().Where(f => f.Item1 != "website").Append(("website", site)).ToArray();
        var r = await Post(fields);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("website", await ErrorText(r), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("+1 (816) 555-0100 ext 12", true)]
    [InlineData("816.555.0100", true)]
    [InlineData("call me", false)]
    [InlineData("555-CALL", false)]
    public async Task Phone_allows_digits_and_punctuation_and_ext_only(string phone, bool ok)
    {
        var fields = Business().Where(f => f.Item1 != "phone").Append(("phone", phone)).ToArray();
        var r = await Post(fields);
        Assert.Equal(ok ? HttpStatusCode.Created : HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Theory]
    [InlineData("jane@example.com", true)]
    [InlineData("a@b.co", true)]
    [InlineData("nope", false)]
    [InlineData("a@b", false)]
    [InlineData("a b@example.com", false)]
    public async Task Email_must_look_like_an_email(string email, bool ok)
    {
        var fields = Business().Where(f => f.Item1 != "email").Append(("email", email)).ToArray();
        var r = await Post(fields);
        Assert.Equal(ok ? HttpStatusCode.Created : HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Create_then_get_returns_the_card_and_never_the_token_or_hash()
    {
        var made = await CreateOk(_c, Business());
        Assert.Matches("^[0-9A-Za-z]{12}$", made.Id);
        Assert.Equal($"/c/{made.Id}", made.Url);
        Assert.False(string.IsNullOrEmpty(made.ManageToken));

        var r = await _c.GetAsync($"/api/cards/{made.Id}");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var raw = await r.Content.ReadAsStringAsync();
        Assert.DoesNotContain(made.ManageToken, raw);
        Assert.DoesNotContain("hash", raw, StringComparison.OrdinalIgnoreCase);
        var card = await Json(await _c.GetAsync($"/api/cards/{made.Id}"));
        Assert.Equal("business", card.GetProperty("kind").GetString());
        Assert.Equal("Jane Smith", card.GetProperty("name").GetString());
        Assert.Equal("Engineer", card.GetProperty("title").GetString());
        Assert.False(card.GetProperty("hasPhoto").GetBoolean());
        Assert.False(card.GetProperty("hasLogo").GetBoolean());
    }

    [Fact]
    public async Task Greeting_card_round_trips()
    {
        var made = await CreateOk(_c, Greeting("anniversary", "Happy anniversary"));
        var card = await Json(await _c.GetAsync($"/api/cards/{made.Id}"));
        Assert.Equal("anniversary", card.GetProperty("kind").GetString());
        Assert.Equal("Sam", card.GetProperty("toName").GetString());
        Assert.Equal("Alex", card.GetProperty("fromName").GetString());
        Assert.Equal("Happy anniversary", card.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Html_in_text_is_stored_unchanged_as_text()
    {
        const string evil = "<script>alert(1)</script><img src=x onerror=alert(2)>";
        var made = await CreateOk(_c, Greeting(message: evil));
        var card = await Json(await _c.GetAsync($"/api/cards/{made.Id}"));
        Assert.Equal(evil, card.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Newlines_in_a_message_are_kept_but_control_characters_are_dropped()
    {
        var made = await CreateOk(_c, Greeting(message: "line one\nline two\u0007\u0000 end"));
        var card = await Json(await _c.GetAsync($"/api/cards/{made.Id}"));
        Assert.Equal("line one\nline two end", card.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Emoji_accents_and_right_to_left_text_round_trip()
    {
        var text = "Joyeux anniversaire Zoë 🎉🎂 שלום مرحبا";
        var made = await CreateOk(_c, Greeting(message: text));
        var card = await Json(await _c.GetAsync($"/api/cards/{made.Id}"));
        Assert.Equal(text, card.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Limits_count_emoji_as_one_character_each()
    {
        var ok = await Post(Greeting(message: string.Concat(Enumerable.Repeat("🎉", 500))));
        Assert.Equal(HttpStatusCode.Created, ok.StatusCode);
        var tooLong = await Post(Greeting(message: string.Concat(Enumerable.Repeat("🎉", 501))));
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
    }

    [Fact]
    public async Task Whitespace_is_trimmed_and_blank_required_fields_count_as_missing()
    {
        var made = await CreateOk(_c, Business("  Jane  "));
        var card = await Json(await _c.GetAsync($"/api/cards/{made.Id}"));
        Assert.Equal("Jane", card.GetProperty("name").GetString());

        var blank = await Post(("kind", "business"), ("name", "   "));
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
    }

    [Fact]
    public async Task Unknown_or_malformed_ids_are_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _c.GetAsync("/api/cards/doesnotexist")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _c.GetAsync("/api/cards/abc")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _c.GetAsync("/api/cards/'%20OR%201=1")).StatusCode);
    }

    [Fact]
    public async Task Responses_carry_noindex_and_no_referrer_headers()
    {
        var made = await CreateOk(_c, Greeting());
        foreach (var r in new[] { await _c.GetAsync($"/api/cards/{made.Id}"), await _c.GetAsync("/api/cards/missing000000") })
        {
            Assert.Equal("noindex, nofollow", r.Headers.GetValues("X-Robots-Tag").Single());
            Assert.Equal("no-referrer", r.Headers.GetValues("Referrer-Policy").Single());
        }
    }

    [Fact]
    public async Task Post_that_is_not_a_form_is_refused()
    {
        var r = await _c.PostAsync("/api/cards", new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Every_card_gets_its_own_id_and_token()
    {
        var a = await CreateOk(_c, Greeting());
        var b = await CreateOk(_c, Greeting());
        Assert.NotEqual(a.Id, b.Id);
        Assert.NotEqual(a.ManageToken, b.ManageToken);
    }
}
