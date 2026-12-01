namespace BowlingApi.DTO;

public class ScoreboardPlayerDto
{
    public Guid PlayerId { get; set; }

    public string PlayerName { get; set; } = string.Empty;

    public int TurnOrder { get; set; }

    public int TotalScore { get; set; }

    public IReadOnlyList<TurnDto> Turns { get; set; } = Array.Empty<TurnDto>(); // length 10 F1..F10
}
