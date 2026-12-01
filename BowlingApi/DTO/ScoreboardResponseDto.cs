namespace BowlingApi.DTO;

public class ScoreboardResponseDto
{
    public Guid GameId { get; set; }

    public Guid SessionId { get; set; }

    public string Status { get; set; } = string.Empty;

    public IReadOnlyList<ScoreboardPlayerDto> Players { get; set; } = Array.Empty<ScoreboardPlayerDto>();
}
