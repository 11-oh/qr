using System.Net;
using Microsoft.Extensions.DependencyInjection;
using static QrCode.Tests.Cards.CardTestKit;

namespace QrCode.Tests.Cards;

public class CardManageTests : IClassFixture<CardsFactory>
{
    private readonly CardsFactory _f;
    private readonly HttpClient _c;
    public CardManageTests(CardsFactory f) { _f = f; _c = f.CreateClient(); }

    private static HttpRequestMessage Delete(string id, string? token)
    {
        var req = new HttpRequestMessage(HttpMethod.Delete, $"/api/cards/{id}");
        if (token is not null) req.Headers.Add("X-Manage-Token", token);
        return req;
    }

    private async Task<Created> WithImages() =>
        (await Json(await _c.PostAsync("/api/cards", ImageKit.WithFiles(Business(),
            ("photo", "p.png", ImageKit.Png(50, 50)), ("logo", "l.png", ImageKit.Png(50, 50)))))) is var j
            ? new Created(j.GetProperty("id").GetString()!, j.GetProperty("url").GetString()!, j.GetProperty("manageToken").GetString()!)
            : throw new InvalidOperationException();

    [Fact]
    public async Task Delete_with_the_right_token_removes_the_card_and_images()
    {
        var made = await WithImages();
        var r = await _c.SendAsync(Delete(made.Id, made.ManageToken));
        Assert.Equal(HttpStatusCode.NoContent, r.StatusCode);

        using var scope = _f.Services.CreateScope();
        Assert.False(scope.ServiceProvider.GetRequiredService<CardsDb>().Cards.Any(c => c.Id == made.Id));
    }

    [Fact]
    public async Task Delete_with_wrong_missing_or_other_cards_token_is_404()
    {
        var a = await CreateOk(_c, Greeting());
        var b = await CreateOk(_c, Greeting());
        Assert.Equal(HttpStatusCode.NotFound, (await _c.SendAsync(Delete(a.Id, "wrong"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _c.SendAsync(Delete(a.Id, null))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _c.SendAsync(Delete(a.Id, b.ManageToken))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _c.GetAsync($"/api/cards/{a.Id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_twice_is_404_the_second_time()
    {
        var made = await CreateOk(_c, Greeting());
        Assert.Equal(HttpStatusCode.NoContent, (await _c.SendAsync(Delete(made.Id, made.ManageToken))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _c.SendAsync(Delete(made.Id, made.ManageToken))).StatusCode);
    }

    [Fact]
    public async Task Deleted_card_get_and_images_are_404()
    {
        var made = await WithImages();
        await _c.SendAsync(Delete(made.Id, made.ManageToken));
        foreach (var path in new[] { "", "/photo", "/logo" })
            Assert.Equal(HttpStatusCode.NotFound, (await _c.GetAsync($"/api/cards/{made.Id}{path}")).StatusCode);
    }

    [Fact]
    public async Task Delete_and_unknown_id_give_identical_404_bodies()
    {
        var real = await CreateOk(_c, Greeting());
        var wrongToken = await _c.SendAsync(Delete(real.Id, "nope"));
        var unknown = await _c.SendAsync(Delete("zzzzzzzzzzzz", "nope"));
        Assert.Equal(await wrongToken.Content.ReadAsStringAsync(), await unknown.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Report_is_stored()
    {
        var made = await CreateOk(_c, Greeting());
        var r = await _c.PostAsync($"/api/cards/{made.Id}/report", Form(("reason", "Offensive message")));
        Assert.Equal(HttpStatusCode.NoContent, r.StatusCode);

        using var scope = _f.Services.CreateScope();
        var report = scope.ServiceProvider.GetRequiredService<CardsDb>().Reports.Single(x => x.CardId == made.Id);
        Assert.Equal("Offensive message", report.Reason);
    }

    [Fact]
    public async Task Report_needs_a_reason_and_a_real_card()
    {
        var made = await CreateOk(_c, Greeting());
        Assert.Equal(HttpStatusCode.BadRequest, (await _c.PostAsync($"/api/cards/{made.Id}/report", Form(("reason", "  ")))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _c.PostAsync($"/api/cards/{made.Id}/report", Form(("reason", new string('x', 301))))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _c.PostAsync("/api/cards/zzzzzzzzzzzz/report", Form(("reason", "x")))).StatusCode);
    }

    [Fact]
    public async Task Create_is_rate_limited()
    {
        using var f = CardsFactory.With(("RateLimits:CreatePerHour", "2"));
        var c = f.CreateClient();
        Assert.Equal(HttpStatusCode.Created, (await c.PostAsync("/api/cards", Form(Greeting()))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await c.PostAsync("/api/cards", Form(Greeting()))).StatusCode);
        var third = await c.PostAsync("/api/cards", Form(Greeting()));
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
        Assert.False(string.IsNullOrEmpty(await ErrorText(third)));
    }

    [Fact]
    public async Task Delete_attempts_are_rate_limited()
    {
        using var f = CardsFactory.With(("RateLimits:DeletePerHour", "3"));
        var c = f.CreateClient();
        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.NotFound, (await c.SendAsync(Delete("zzzzzzzzzzzz", "guess"))).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await c.SendAsync(Delete("zzzzzzzzzzzz", "guess"))).StatusCode);
    }
}
