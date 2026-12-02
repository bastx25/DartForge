using DartForge.Api.Interfaces;
using DartForge.Contracts.Groups;
using DartForge.Contracts.Matches;
using DartForge.Contracts.Public;
using DartForge.Contracts.Tournaments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DartForge.Api.Controllers;

[Route("api/public/tournaments")]
[ApiController]
[AllowAnonymous]
public class PublicTournamentController : ControllerBase
{
    private readonly IPublicTournamentService _publicTournamentService;

    public PublicTournamentController(IPublicTournamentService publicTournamentService)
    {
        _publicTournamentService = publicTournamentService;
    }

    [HttpGet("{code}")]
    public async Task<ActionResult<PublicTournamentDto>> GetByCode([FromRoute] string code)
    {
        var tournament = await _publicTournamentService.GetTournamentByCodeAsync(code);
        if (tournament is null)
        {
            return NotFound(new { message = $"Kein Turnier mit dem Code '{code}' gefunden." });
        }

        return Ok(tournament);
    }

    [HttpGet("by-id/{id:int}")]
    public async Task<ActionResult<PublicTournamentDto>> GetById([FromRoute] int id)
    {
        var tournament = await _publicTournamentService.GetTournamentByIdAsync(id);
        if (tournament is null)
        {
            return NotFound(new { message = $"Turnier mit ID {id} nicht gefunden." });
        }

        return Ok(tournament);
    }

    [HttpGet("active")]
    public async Task<ActionResult<IEnumerable<TournamentDto>>> GetActive()
    {
        var tournaments = await _publicTournamentService.GetActivePublicTournamentsAsync();
        return Ok(tournaments);
    }

    [HttpGet("{code}/groups/{groupId:int}/matches")]
    public async Task<ActionResult<IEnumerable<MatchDto>>> GetGroupMatches(
        [FromRoute] string code,
        [FromRoute] int groupId,
        CancellationToken cancellationToken = default)
    {
        var matches = await _publicTournamentService.GetGroupMatchesAsync(code, groupId, cancellationToken);
        if (matches is null)
        {
            return NotFound(new { message = "Gruppe oder Turnier nicht gefunden." });
        }

        return Ok(matches);
    }

    [HttpGet("{code}/groups/{groupId:int}/standings")]
    public async Task<ActionResult<GroupStandingsDto>> GetGroupStandings(
        [FromRoute] string code,
        [FromRoute] int groupId,
        CancellationToken cancellationToken = default)
    {
        var standings = await _publicTournamentService.GetGroupStandingsAsync(code, groupId, cancellationToken);
        if (standings is null)
        {
            return NotFound(new { message = "Gruppe oder Turnier nicht gefunden." });
        }

        return Ok(standings);
    }

    [HttpGet("{code}/brackets/{bracketId:int}/matches")]
    public async Task<ActionResult<IEnumerable<MatchDto>>> GetBracketMatches(
        [FromRoute] string code,
        [FromRoute] int bracketId,
        CancellationToken cancellationToken = default)
    {
        var matches = await _publicTournamentService.GetBracketMatchesAsync(code, bracketId, cancellationToken);
        if (matches is null)
        {
            return NotFound(new { message = "Bracket oder Turnier nicht gefunden." });
        }

        return Ok(matches);
    }
}
