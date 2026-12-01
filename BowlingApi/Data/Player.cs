namespace BowlingApi.Data;

public class Player
{
    public Guid PlayerId { get; set; }

    public Guid GameSessionId { get; set; }

    public GameSession? GameSession { get; set; }

    public string Name { get; set; } = string.Empty;

    public int TurnOrder { get; set; }

    public ICollection<Turn> Turns { get; set; } = new List<Turn>();
}
