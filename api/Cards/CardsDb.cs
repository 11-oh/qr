using Microsoft.EntityFrameworkCore;

public class CardsDb(DbContextOptions<CardsDb> options) : DbContext(options)
{
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<CardReport> Reports => Set<CardReport>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Card>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Id).HasMaxLength(12);
            e.Property(c => c.Kind).HasMaxLength(16);
        });
        // Reports deliberately have no foreign key: they outlive a deleted card.
        b.Entity<CardReport>().HasIndex(r => r.CardId);
    }
}
