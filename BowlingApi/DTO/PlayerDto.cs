namespace BowlingApi.DTO;

public class PlayerDto
{
    public Guid PlayerId { get; set; }

    public string Name { get; set; } = string.Empty;

    public int TurnOrder { get; set; }
}
