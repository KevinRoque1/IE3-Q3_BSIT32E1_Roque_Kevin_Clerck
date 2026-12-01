namespace BowlingApi.DTO;

public class TurnDto
{
    public string TurnId { get; set; } = string.Empty; // F1..F10

    public int TurnNumber { get; set; }

    public string ScoreText { get; set; } = string.Empty; // simple text as displayed UI
}
