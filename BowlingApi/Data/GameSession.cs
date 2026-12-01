namespace BowlingApi.Data;

public class GameSession
{
    public Guid GameSessionId { get; set; }

    public string Status { get; set; } = "InProgress";

    public ICollection<Player> Players { get; set; } = new List<Player>();

    public ICollection<Turn> Turns { get; set; } = new List<Turn>();
}
