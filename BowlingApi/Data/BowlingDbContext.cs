using Microsoft.EntityFrameworkCore;

namespace BowlingApi.Data;

public class BowlingDbContext : DbContext
{
    public BowlingDbContext(DbContextOptions<BowlingDbContext> options) : base(options) { }

    public DbSet<GameSession> GameSessions => Set<GameSession>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<Turn> Turns => Set<Turn>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<GameSession>(e =>
        {
            e.HasKey(g => g.GameSessionId);
            e.Property(g => g.Status).IsRequired().HasMaxLength(20);
        });

        modelBuilder.Entity<Player>(e =>
        {
            e.HasKey(p => p.PlayerId);
            e.Property(p => p.Name).IsRequired().HasMaxLength(50);

            e.HasOne(p => p.GameSession)
             .WithMany(g => g.Players)
             .HasForeignKey(p => p.GameSessionId)
             .OnDelete(DeleteBehavior.Restrict);

            // one turn order per player inside a game
            e.HasIndex(p => new { p.GameSessionId, p.TurnOrder }).IsUnique();
        });

        modelBuilder.Entity<Turn>(e =>
        {
            // UNIQUE (GameSessionId, PlayerId, TurnId): a player can only have one F1, one F2, ...
            e.HasKey(t => new { t.GameSessionId, t.PlayerId, t.TurnId });

            e.Property(t => t.TurnId).IsRequired().HasMaxLength(3);
            e.Property(t => t.ScoreText).IsRequired().HasMaxLength(10);

            e.HasOne<GameSession>()
             .WithMany(g => g.Turns)
             .HasForeignKey(t => t.GameSessionId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(t => t.Player)
             .WithMany(p => p.Turns)
             .HasForeignKey(t => t.PlayerId)
             .OnDelete(DeleteBehavior.Restrict);

            // UNIQUE (GameSessionId, PlayerId, TurnNumber)
            e.HasIndex(t => new { t.GameSessionId, t.PlayerId, t.TurnNumber }).IsUnique();

            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Turn_TurnNumber", "\"TurnNumber\" BETWEEN 1 AND 10");
                t.HasCheckConstraint("CK_Turn_TurnId",
                    "\"TurnId\" IN ('F1','F2','F3','F4','F5','F6','F7','F8','F9','F10')");
            });
        });
    }
}