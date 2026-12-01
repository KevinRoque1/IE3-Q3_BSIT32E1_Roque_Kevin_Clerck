namespace BowlingApi.DTO;

public class RecordTurnRequest
{
    public Guid? GameId { get; set; } // required unless SessionId is supplied

    public Guid? SessionId { get; set; } // alias; required unless GameId is supplied

    public Guid PlayerId { get; set; } // required

    public string TurnId { get; set; } = string.Empty; // required F1, F2, ..., F10

    public string ScoreText { get; set; } = string.Empty; // required; as displayed UI; simple text
}
