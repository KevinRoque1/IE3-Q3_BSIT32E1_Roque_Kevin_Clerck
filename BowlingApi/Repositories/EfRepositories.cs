using BowlingApi.Data;
using Microsoft.EntityFrameworkCore;

namespace BowlingApi.Repositories;

public class GameRepository : IGameRepository
{
    private readonly BowlingDbContext _db;
    public GameRepository(BowlingDbContext db) => _db = db;

    public async Task AddAsync(GameSession game, CancellationToken ct) =>
        await _db.GameSessions.AddAsync(game, ct);

    public Task<GameSession?> GetByIdAsync(Guid gameId, CancellationToken ct) =>
        _db.GameSessions.FirstOrDefaultAsync(g => g.GameSessionId == gameId, ct);

    public Task<GameSession?> GetWithPlayersAndTurnsAsync(Guid gameId, CancellationToken ct) =>
        _db.GameSessions.AsNoTracking()
           .Include(g => g.Players).ThenInclude(p => p.Turns)
           .AsSplitQuery()
           .FirstOrDefaultAsync(g => g.GameSessionId == gameId, ct);
}

public class PlayerRepository : IPlayerRepository
{
    private readonly BowlingDbContext _db;
    public PlayerRepository(BowlingDbContext db) => _db = db;

    public async Task AddRangeAsync(IEnumerable<Player> players, CancellationToken ct) =>
        await _db.Players.AddRangeAsync(players, ct);

    public Task<Player?> GetAsync(Guid gameId, Guid playerId, CancellationToken ct) =>
        _db.Players.AsNoTracking()
           .FirstOrDefaultAsync(p => p.GameSessionId == gameId && p.PlayerId == playerId, ct);
}

public class TurnRepository : ITurnRepository
{
    private readonly BowlingDbContext _db;
    public TurnRepository(BowlingDbContext db) => _db = db;

    public async Task AddRangeAsync(IEnumerable<Turn> turns, CancellationToken ct) =>
        await _db.Turns.AddRangeAsync(turns, ct);

    public Task<List<Turn>> GetForPlayerAsync(Guid gameId, Guid playerId, CancellationToken ct) =>
        _db.Turns.AsNoTracking()
           .Where(t => t.GameSessionId == gameId && t.PlayerId == playerId)
           .OrderBy(t => t.TurnNumber)
           .ToListAsync(ct);

    public async Task<bool> TryRecordScoreAsync(Guid gameId, Guid playerId, string turnId, string scoreText, CancellationToken ct)
    {
        // UPDATE ... WHERE ScoreText = '' -> if two requests race, only one can change a row
        var rows = await _db.Turns
            .Where(t => t.GameSessionId == gameId && t.PlayerId == playerId
                        && t.TurnId == turnId && t.ScoreText == "")
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.ScoreText, scoreText), ct);
        return rows == 1;
    }
}

public class UnitOfWork : IUnitOfWork
{
    private readonly BowlingDbContext _db;
    public UnitOfWork(BowlingDbContext db) => _db = db;

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);

    public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, CancellationToken ct)
    {
        // if anything throws before CommitAsync, disposing the transaction rolls everything back
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var result = await work();
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return result;
    }
}