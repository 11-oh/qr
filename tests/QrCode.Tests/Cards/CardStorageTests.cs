using Microsoft.Extensions.DependencyInjection;

namespace QrCode.Tests.Cards;

public class CardStorageTests : IClassFixture<CardsFactory>
{
    private readonly CardsFactory _factory;
    public CardStorageTests(CardsFactory factory) => _factory = factory;

    [Fact]
    public void The_database_is_created_at_startup_and_round_trips_a_card()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CardsDb>();
        Assert.True(db.Database.CanConnect());

        var id = CardId.New();
        db.Cards.Add(new Card { Id = id, Kind = "birthday", Message = "Happy birthday 🎉", ManageTokenHash = ManageToken.Hash("t") });
        db.SaveChanges();

        var back = db.Cards.Single(c => c.Id == id);
        Assert.Equal("Happy birthday 🎉", back.Message);
        Assert.True(back.CreatedUtc > DateTime.UtcNow.AddMinutes(-1));
    }
}
