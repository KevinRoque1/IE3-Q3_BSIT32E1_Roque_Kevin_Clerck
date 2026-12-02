using BowlingApi.DTO;
using BowlingApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace BowlingApi.Controllers;

[ApiController]
[Route("api/[controller]")]   // GameController -> /api/game
public class GameController : ControllerBase
{
    private readonly IGameService _service;
    public GameController(IGameService service) => _service = service;

    [HttpPost("start")]
    public Task<IActionResult> Start([FromBody] RegisterPlayersRequest request, CancellationToken ct) =>
        RunAsync(async () =>
        {
            var result = await _service.StartGameAsync(request, ct);
            return Created($"/api/game/scoreboard?gameId={result.GameId}", result);   // 201
        });

    [HttpPost("turn")]
    public Task<IActionResult> Turn([FromBody] RecordTurnRequest request, CancellationToken ct) =>
        RunAsync(async () => Ok(await _service.RecordTurnAsync(request, ct)));

    [HttpGet("scoreboard")]
    public Task<IActionResult> Scoreboard([FromQuery] Guid? gameId, [FromQuery] Guid? sessionId, CancellationToken ct) =>
        RunAsync(async () => Ok(await _service.GetScoreboardAsync(gameId, sessionId, ct)));

    [HttpPost("finish")]
    public Task<IActionResult> Finish([FromBody] FinishGameRequest request, CancellationToken ct) =>
        RunAsync(async () => Ok(await _service.FinishGameAsync(request, ct)));

    // Turns the service's exceptions into HTTP status codes. No DbContext and no scoring in here.
    private async Task<IActionResult> RunAsync(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (BadRequestException ex) { return Problem(ex.Message, statusCode: StatusCodes.Status400BadRequest, title: "Bad request"); }
        catch (NotFoundException ex) { return Problem(ex.Message, statusCode: StatusCodes.Status404NotFound, title: "Not found"); }
        catch (ConflictException ex) { return Problem(ex.Message, statusCode: StatusCodes.Status409Conflict, title: "Conflict"); }
    }
}