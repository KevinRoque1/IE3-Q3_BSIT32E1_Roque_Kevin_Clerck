namespace BowlingApi.DTO;

public class FinishGameRequest
{
    public Guid? GameId { get; set; }     // exactly one of GameId / SessionId
    public Guid? SessionId { get; set; }  // alias
}