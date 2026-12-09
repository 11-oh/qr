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

            CardImages.Processed? photo = null, logo = null;
            foreach (var (field, maxSide) in new[] { ("photo", CardImages.MaxPhotoSide), ("logo", CardImages.MaxLogoSide) })
            {
                var file = form.Files.GetFile(field);
                if (file is null || file.Length == 0) continue;
                if (CardKinds.IsGreeting(clean.Kind!)) return Results.BadRequest(new { error = $"Greeting cards can't have a {field}." });
                if (file.Length > CardImages.MaxBytes) return Results.BadRequest(new { error = $"The {field} must be 1 MB or smaller." });
                using var ms = new MemoryStream();
                await file.CopyToAsync(ms);
                var (image, imageError) = CardImages.Process(field, ms.ToArray(), maxSide);
                if (image is null) return Results.BadRequest(new { error = imageError });
                if (field == "photo") photo = image; else logo = image;
            }

            var token = ManageToken.New();
            var card = new Card
            {
                Id = CardId.New(),
                Kind = clean.Kind!,
                Name = clean.Name!, Title = clean.Title!, Phone = clean.Phone!, Email = clean.Email!, Website = clean.Website!,
                ToName = clean.ToName!, Message = clean.Message!, FromName = clean.FromName!,
                PhotoBytes = photo?.Bytes, PhotoType = photo?.ContentType,
                LogoBytes = logo?.Bytes, LogoType = logo?.ContentType,
                ManageTokenHash = ManageToken.Hash(token),
                CreatedUtc = DateTime.UtcNow
            };
            db.Cards.Add(card);
            await db.SaveChangesAsync();

            return Results.Created($"/api/cards/{card.Id}", new { id = card.Id, url = $"/c/{card.Id}", manageToken = token });
        }).DisableAntiforgery().RequireRateLimiting("create")
          .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(2_621_440)); // two 1 MB images plus text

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

        // Wrong token, missing token and unknown card all look the same, so ids and tokens can't be probed.
        cards.MapDelete("/{id}", async (string id, HttpRequest request, CardsDb db) =>
        {
            var token = request.Headers["X-Manage-Token"].ToString();
            var card = IdShape.IsMatch(id) ? await db.Cards.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id) : null;
            var ok = ManageToken.Matches(token, card?.ManageTokenHash ?? new byte[32]) && card is not null;
            if (!ok) return NotFound();
            // One statement: if another request deleted it first, zero rows go and this one is a 404 too.
            var removed = await db.Cards.Where(c => c.Id == id).ExecuteDeleteAsync();
            return removed == 0 ? NotFound() : Results.NoContent();
        }).RequireRateLimiting("delete");

        cards.MapPost("/{id}/report", async (string id, HttpRequest request, CardsDb db) =>
        {
            if (!request.HasFormContentType) return Results.BadRequest(new { error = "Send the report as a form." });
            IFormCollection form;
            try { form = await request.ReadFormAsync(); }
            catch (Exception ex) when (ex is InvalidDataException or BadHttpRequestException or IOException)
            {
                return Results.BadRequest(new { error = "That report could not be read." });
            }
            var reason = (form["reason"].ToString() ?? "").Trim();
            if (reason.Length == 0) return Results.BadRequest(new { error = "Please say why you are reporting this card." });
            if (new System.Globalization.StringInfo(reason).LengthInTextElements > 300)
                return Results.BadRequest(new { error = "'reason' must be 300 characters or fewer." });
            if (await Find(db, id) is null) return NotFound();
            db.Reports.Add(new CardReport { CardId = id, Reason = reason });
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).DisableAntiforgery().RequireRateLimiting("report")
          .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(8 * 1024));

        cards.MapGet("/{id}/contact.vcf", async (string id, CardsDb db) =>
        {
            var card = await Find(db, id);
            if (card is null || card.Kind != "business") return NotFound();
            return Results.File(System.Text.Encoding.UTF8.GetBytes(VCard.Build(card)), "text/vcard; charset=utf-8", "contact.vcf");
        });

        // The QR code for a card points at its public page: {PublicBaseUrl}/c/{id}.
        cards.MapGet("/{id}/qr", async (string id, string? format, int? width, string? dark, string? light, string? ecc,
            bool? download, bool? withLogo, CardsDb db, IConfiguration config) =>
        {
            var card = await Find(db, id);
            if (card is null) return NotFound();
            var baseUrl = (config["PublicBaseUrl"] ?? "").TrimEnd('/');
            // A business card's own (already cleaned) logo can go in the middle of its QR code.
            var logo = withLogo == true ? card.LogoBytes : null;
            return QrService.Render(new QrRequest($"{baseUrl}/c/{id}", format, null, width, dark, light, ecc, download, logo, null, null));
        });

        cards.MapGet("/{id}/photo", async (string id, CardsDb db) =>
        {
            var card = await Find(db, id);
            return card?.PhotoBytes is { Length: > 0 } ? Image(card.PhotoBytes, card.PhotoType) : NotFound();
        });

        cards.MapGet("/{id}/logo", async (string id, CardsDb db) =>
        {
            var card = await Find(db, id);
            return card?.LogoBytes is { Length: > 0 } ? Image(card.LogoBytes, card.LogoType) : NotFound();
        });
    }

    private static IResult Image(byte[] bytes, string? type) => new ImageResult(bytes, type ?? "image/png");

    private sealed class ImageResult(byte[] bytes, string type) : IResult
    {
        public async Task ExecuteAsync(HttpContext ctx)
        {
            ctx.Response.ContentType = type;
            ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
            // Not cached: once a card is deleted its photo must stop being served from browser or shared caches.
            ctx.Response.Headers["Cache-Control"] = "private, no-cache";
            await ctx.Response.Body.WriteAsync(bytes);
        }
    }

    internal static Task<Card?> Find(CardsDb db, string id) =>
        IdShape.IsMatch(id) ? db.Cards.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id) : Task.FromResult<Card?>(null);

    internal static IResult NotFound() => Results.NotFound(new { error = "This card isn't available." });
}
