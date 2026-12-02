using System.Security.Claims;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Statistics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DartForge.Api.Controllers;

[Authorize]
[Route("api/tournaments/{tournamentId:int}/statistics")]
[ApiController]
public class TournamentStatisticsController : ControllerBase
{
    private readonly ITournamentStatisticsService _statisticsService;

    public TournamentStatisticsController(ITournamentStatisticsService statisticsService)
    {
        _statisticsService = statisticsService;
    }

    private string GetCurrentOwnerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("Benutzer ist nicht authentifiziert.");
    }

    [HttpGet]
    public async Task<ActionResult<TournamentStatisticsDto>> GetTournamentStatistics(
        [FromRoute] int tournamentId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var statistics = await _statisticsService.GetTournamentStatisticsAsync(
            tournamentId,
            userId,
            cancellationToken);

        if (statistics is null)
        {
            return NotFound(new { message = "Turnier nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(statistics);
    }

    [HttpGet("groups/{groupId:int}")]
    public async Task<ActionResult<GroupStatisticsDto>> GetGroupStatistics(
        [FromRoute] int tournamentId,
        [FromRoute] int groupId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var statistics = await _statisticsService.GetGroupStatisticsAsync(
            tournamentId,
            groupId,
            userId,
            cancellationToken);

        if (statistics is null)
        {
            return NotFound(new { message = "Gruppe nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(statistics);
    }

    [HttpGet("brackets/{bracketId:int}")]
    public async Task<ActionResult<BracketStatisticsDto>> GetBracketStatistics(
        [FromRoute] int tournamentId,
        [FromRoute] int bracketId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var statistics = await _statisticsService.GetBracketStatisticsAsync(
            tournamentId,
            bracketId,
            userId,
            cancellationToken);

        if (statistics is null)
        {
            return NotFound(new { message = "Bracket nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(statistics);
    }
}
