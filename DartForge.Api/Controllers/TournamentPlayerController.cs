using System.Security.Claims;
using DartForge.Api.Interfaces;
using DartForge.Contracts.TournamentPlayers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DartForge.Api.Controllers;

[Authorize]
[Route("api/tournamentplayers")]
[ApiController]
public class TournamentPlayerController : ControllerBase
{
    private readonly ITournamentPlayerService _tournamentPlayerService;

    public TournamentPlayerController(ITournamentPlayerService tournamentPlayerService)
    {
        _tournamentPlayerService = tournamentPlayerService;
    }

    private string GetCurrentOwnerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("Benutzer ist nicht authentifiziert.");
    }

    [HttpGet("tournament/{tournamentId:int}")]
    public async Task<ActionResult<IEnumerable<TournamentPlayerDto>>> GetByTournament(
        [FromRoute] int tournamentId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var players = await _tournamentPlayerService.GetByTournamentIdAsync(tournamentId, userId, cancellationToken);
        if (players is null)
        {
            return NotFound(new { message = "Turnier nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(players);
    }

    [HttpPost]
    public async Task<ActionResult<TournamentPlayerDto>> AddPlayer(
        [FromBody] CreateTournamentPlayerDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        try
        {
            var created = await _tournamentPlayerService.AddPlayerToTournamentAsync(dto, userId, cancellationToken);
            if (created is null)
            {
                return NotFound(new { message = "Turnier nicht gefunden oder Zugriff verweigert." });
            }

            return Ok(created);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TournamentPlayerDto>> Update(
        [FromRoute] int id,
        [FromBody] UpdateTournamentPlayerDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        try
        {
            var updated = await _tournamentPlayerService.UpdateAsync(id, dto, userId, cancellationToken);
            if (updated is null)
            {
                return NotFound(new { message = "Turnierspieler nicht gefunden oder Zugriff verweigert." });
            }

            return Ok(updated);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut]
    public async Task<ActionResult<IEnumerable<TournamentPlayerDto>>> BulkUpdate(
        [FromBody] IEnumerable<BulkUpdateTournamentPlayerDto> items,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        try
        {
            var updated = await _tournamentPlayerService.BulkUpdateAsync(items, userId, cancellationToken);
            return Ok(updated);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Remove(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        try
        {
            var deleted = await _tournamentPlayerService.RemoveFromTournamentAsync(id, userId, cancellationToken);
            if (!deleted)
            {
                return NotFound(new { message = "Turnierspieler nicht gefunden oder Zugriff verweigert." });
            }

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
