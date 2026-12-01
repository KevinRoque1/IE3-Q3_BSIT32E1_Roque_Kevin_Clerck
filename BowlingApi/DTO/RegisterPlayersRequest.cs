namespace BowlingApi.DTO;

public class RegisterPlayersRequest
{
    public string[] Players { get; set; } = Array.Empty<string>();
}
