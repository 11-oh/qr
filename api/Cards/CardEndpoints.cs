using Microsoft.EntityFrameworkCore;

public static class CardEndpoints
{
    private static readonly System.Text.RegularExpressions.Regex IdShape = new("^[0-9A-Za-z]{12}$");

    public static void MapCards(this WebApplication app)
    {
        var cards = app.MapGroup("/api/cards");

        // Cards hold personal details: keep them out of search engines and out of Referer headers.
        cards.AddEndpointFilter(async (ctx, next) =>
        {
            var headers = ctx.HttpContext.Response.Headers;
            headers["X-Robots-Tag"] = "noindex, nofollow";
            headers["Referrer-Policy"] = "no-referrer";
            return await next(ctx);
        });

        cards.MapPost("/", async (HttpRequest request, CardsDb db) =>
        {
            if (!request.HasFormContentType)
                return Results.BadRequest(new { error = "Send the card as multipart/form-data." });

            IFormCollection form;
            try { form = await request.ReadFormAsync(); }
            catch (Exception ex) when (ex is InvalidDataException or BadHttpRequestException or IOException)
            {
                return Results.BadRequest(new { error = "That upload could not be read." });
            }

            string? F(string name) => form.TryGetValue(name, out var v) ? v.ToString() : null;
            var (clean, error) = CardValidator.Validate(new CardInput(
                F("kind"), F("name"), F("title"), F("phone"), F("email"), F("website"),
                F("toName"), F("message"), F("fromName")));
            if (clean is null) return Results.BadRequest(new { error });

            var token = ManageToken.New();
            var card = new Card
            {
                Id = CardId.New(),
                Kind = clean.Kind!,
                Name = clean.Name!, Title = clean.Title!, Phone = clean.Phone!, Email = clean.Email!, Website = clean.Website!,
                ToName = clean.ToName!, Message = clean.Message!, FromName = clean.FromName!,
                ManageTokenHash = ManageToken.Hash(token),
                CreatedUtc = DateTime.UtcNow
            };
            db.Cards.Add(card);
            await db.SaveChangesAsync();

            return Results.Created($"/api/cards/{card.Id}", new { id = card.Id, url = $"/c/{card.Id}", manageToken = token });
        }).DisableAntiforgery();

        cards.MapGet("/{id}", async (string id, CardsDb db) =>
        {
            var card = await Find(db, id);
            if (card is null) return NotFound();
            return Results.Ok(new
            {
                id = card.Id, kind = card.Kind,
                name = card.Name, title = card.Title, phone = card.Phone, email = card.Email, website = card.Website,
                toName = card.ToName, message = card.Message, fromName = card.FromName,
                hasPhoto = card.PhotoBytes is { Length: > 0 }, hasLogo = card.LogoBytes is { Length: > 0 },
                createdUtc = card.CreatedUtc
            });
        });
    }

    internal static Task<Card?> Find(CardsDb db, string id) =>
        IdShape.IsMatch(id) ? db.Cards.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id) : Task.FromResult<Card?>(null);

    internal static IResult NotFound() => Results.NotFound(new { error = "This card isn't available." });
}
