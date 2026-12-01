namespace BowlingApi.Data;

public class Turn
{
    public string TurnId { get; set; } = string.Empty; // F1, F2, ..., F10

    public Guid GameSessionId { get; set; }

    public Guid PlayerId { get; set; }

    public Player? Player { get; set; }

    public int TurnNumber { get; set; } // 1..10

    public string ScoreText { get; set; } = string.Empty; // simple text as displayed on UI
}
