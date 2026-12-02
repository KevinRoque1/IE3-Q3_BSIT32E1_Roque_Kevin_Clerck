using BowlingApi.Data;

namespace BowlingApi.Repositories;

public interface IGameRepository
{
    Task AddAsync(GameSession game, CancellationToken ct);
    Task<GameSession?> GetByIdAsync(Guid gameId, CancellationToken ct);                 // tracked (can be modified)
    Task<GameSession?> GetWithPlayersAndTurnsAsync(Guid gameId, CancellationToken ct);  // read-only, for the scoreboard
}

public interface IPlayerRepository
{
    Task AddRangeAsync(IEnumerable<Player> players, CancellationToken ct);
    Task<Player?> GetAsync(Guid gameId, Guid playerId, CancellationToken ct);
}

public interface ITurnRepository
{
    Task AddRangeAsync(IEnumerable<Turn> turns, CancellationToken ct);
    Task<List<Turn>> GetForPlayerAsync(Guid gameId, Guid playerId, CancellationToken ct);

    /// Atomically fills a still-empty turn. Returns false if somebody already recorded it.
    Task<bool> TryRecordScoreAsync(Guid gameId, Guid playerId, string turnId, string scoreText, CancellationToken ct);
}

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
    Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, CancellationToken ct);
}