using System.Text.RegularExpressions;
using BowlingApi.Data;
using BowlingApi.DTO;
using BowlingApi.Repositories;

namespace BowlingApi.Services;

public interface IGameService
{
    Task<StartGameResponse> StartGameAsync(RegisterPlayersRequest request, CancellationToken ct);
    Task<ScoreboardResponseDto> RecordTurnAsync(RecordTurnRequest request, CancellationToken ct);
    Task<ScoreboardResponseDto> GetScoreboardAsync(Guid? gameId, Guid? sessionId, CancellationToken ct);
    Task<ScoreboardResponseDto> FinishGameAsync(FinishGameRequest request, CancellationToken ct);
}

public class GameService : IGameService
{
    private static readonly Regex TurnIdPattern = new(@"^F([1-9]|10)$", RegexOptions.Compiled);

    private readonly IGameRepository _games;
    private readonly IPlayerRepository _players;
    private readonly ITurnRepository _turns;
    private readonly IUnitOfWork _uow;
    private readonly IScoringService _scoring;

    public GameService(IGameRepository games, IPlayerRepository players, ITurnRepository turns,
                       IUnitOfWork uow, IScoringService scoring)
    {
        _games = games; _players = players; _turns = turns; _uow = uow; _scoring = scoring;
    }

    // ---------- POST /api/game/start ----------
    public async Task<StartGameResponse> StartGameAsync(RegisterPlayersRequest request, CancellationToken ct)
    {
        var names = (request.Players ?? Array.Empty<string>()).Select(n => (n ?? "").Trim()).ToList();
        if (names.Count is < 2 or > 6) throw new BadRequestException("A game needs 2 to 6 players.");
        if (names.Any(n => n.Length == 0)) throw new BadRequestException("Every player needs a name.");
        if (names.Any(n => n.Length > 50)) throw new BadRequestException("Player names are limited to 50 characters.");

        // randomized turn order 1..N (Fisher-Yates)
        var order = Enumerable.Range(1, names.Count).ToArray();
        for (int i = order.Length - 1; i > 0; i--)
        {
            int j = Random.Shared.Next(i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }

        var game = new GameSession { GameSessionId = Guid.NewGuid(), Status = GameStatus.InProgress };
        var players = new List<Player>();
        var turns = new List<Turn>();
        for (int i = 0; i < names.Count; i++)
        {
            var player = new Player
            {
                PlayerId = Guid.NewGuid(),
                GameSessionId = game.GameSessionId,
                Name = names[i],
                TurnOrder = order[i]
            };
            players.Add(player);
            for (int n = 1; n <= 10; n++)   // F1..F10 are created empty; ScoreText "" = not played yet
                turns.Add(new Turn
                {
                    GameSessionId = game.GameSessionId,
                    PlayerId = player.PlayerId,
                    TurnId = $"F{n}",
                    TurnNumber = n,
                    ScoreText = ""
                });
        }

        await _uow.ExecuteInTransactionAsync(async () =>
        {
            await _games.AddAsync(game, ct);
            await _players.AddRangeAsync(players, ct);
            await _turns.AddRangeAsync(turns, ct);
            return true;
        }, ct);

        return new StartGameResponse
        {
            GameId = game.GameSessionId,
            SessionId = game.GameSessionId,
            Status = game.Status,
            Players = players.OrderBy(p => p.TurnOrder)
                             .Select(p => new PlayerDto { PlayerId = p.PlayerId, Name = p.Name, TurnOrder = p.TurnOrder })
                             .ToList()
        };
    }

    // ---------- POST /api/game/turn ----------
    public async Task<ScoreboardResponseDto> RecordTurnAsync(RecordTurnRequest request, CancellationToken ct)
    {
        // 1) checks that need no database -> 400
        Guid gameId = ResolveGameId(request.GameId, request.SessionId);
        if (request.PlayerId == Guid.Empty) throw new BadRequestException("playerId is required.");

        var match = TurnIdPattern.Match(request.TurnId ?? "");
        if (!match.Success) throw new BadRequestException("turnId must be F1..F10.");
        string turnId = match.Value;
        int turnNumber = int.Parse(match.Groups[1].Value);

        _scoring.ParseFrame(request.ScoreText, turnNumber);   // throws 400 when the score is invalid

        // 2) checks that need the database -> 404 / 409, all inside one transaction
        await _uow.ExecuteInTransactionAsync(async () =>
        {
            var game = await _games.GetByIdAsync(gameId, ct)
                       ?? throw new NotFoundException("Game not found.");
            if (game.Status == GameStatus.Completed)
                throw new ConflictException("This game is already completed.");

            _ = await _players.GetAsync(gameId, request.PlayerId, ct)
                ?? throw new NotFoundException("Player not found in this game.");

            var turns = await _turns.GetForPlayerAsync(gameId, request.PlayerId, ct);
            var turn = turns.FirstOrDefault(t => t.TurnNumber == turnNumber)
                       ?? throw new NotFoundException("Turn not found.");

            if (!IsPending(turn))
                throw new ConflictException($"{turnId} was already recorded for this player.");

            int recorded = turns.Count(t => !IsPending(t));
            if (turnNumber != recorded + 1)
                throw new ConflictException($"Out of order: next turn for this player is F{recorded + 1}.");

            if (!await _turns.TryRecordScoreAsync(gameId, request.PlayerId, turnId, request.ScoreText, ct))
                throw new ConflictException($"{turnId} was already recorded for this player.");
            return true;
        }, ct);

        return await BuildScoreboardAsync(gameId, ct);
    }

    // ---------- GET /api/game/scoreboard ----------
    public Task<ScoreboardResponseDto> GetScoreboardAsync(Guid? gameId, Guid? sessionId, CancellationToken ct) =>
        BuildScoreboardAsync(ResolveGameId(gameId, sessionId), ct);

    // ---------- POST /api/game/finish ----------
    public async Task<ScoreboardResponseDto> FinishGameAsync(FinishGameRequest request, CancellationToken ct)
    {
        Guid gameId = ResolveGameId(request.GameId, request.SessionId);

        await _uow.ExecuteInTransactionAsync(async () =>
        {
            var game = await _games.GetByIdAsync(gameId, ct) ?? throw new NotFoundException("Game not found.");
            game.Status = GameStatus.Completed;   // finishing twice is harmless
            return true;
        }, ct);

        return await BuildScoreboardAsync(gameId, ct);
    }

    // ---------- helpers ----------
    private static bool IsPending(Turn t) => string.IsNullOrWhiteSpace(t.ScoreText);

    // exactly one of gameId / sessionId; Guid.Empty counts as "missing"
    private static Guid ResolveGameId(Guid? gameId, Guid? sessionId)
    {
        Guid? g = gameId == Guid.Empty ? null : gameId;
        Guid? s = sessionId == Guid.Empty ? null : sessionId;
        if (g is null && s is null) throw new BadRequestException("Provide gameId or sessionId.");
        if (g is not null && s is not null) throw new BadRequestException("Provide only one of gameId or sessionId, not both.");
        return (g ?? s)!.Value;
    }

    private async Task<ScoreboardResponseDto> BuildScoreboardAsync(Guid gameId, CancellationToken ct)
    {
        var game = await _games.GetWithPlayersAndTurnsAsync(gameId, ct)
                   ?? throw new NotFoundException("Game not found.");

        var players = game.Players.OrderBy(p => p.TurnOrder).Select(p =>
        {
            var turns = p.Turns.OrderBy(t => t.TurnNumber).ToList();
            var played = turns.TakeWhile(t => !IsPending(t)).Select(t => t.ScoreText).ToList();
            return new ScoreboardPlayerDto
            {
                PlayerId = p.PlayerId,
                PlayerName = p.Name,
                TurnOrder = p.TurnOrder,
                TotalScore = _scoring.CalculateTotal(played),   // always computed here, never taken from the client
                Turns = turns.Select(t => new TurnDto
                {
                    TurnId = t.TurnId,
                    TurnNumber = t.TurnNumber,
                    ScoreText = IsPending(t) ? " " : t.ScoreText
                }).ToList()
            };
        }).ToList();

        return new ScoreboardResponseDto
        {
            GameId = game.GameSessionId,
            SessionId = game.GameSessionId,
            Status = game.Status,
            Players = players
        };
    }
}