namespace BowlingApi.DTO;

public class StartGameResponse
{
    public Guid GameId { get; set; }

    public Guid SessionId { get; set; }

    public string Status { get; set; } = string.Empty;

    public IReadOnlyList<PlayerDto> Players { get; set; } = Array.Empty<PlayerDto>();
}
