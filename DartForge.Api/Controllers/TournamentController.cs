using System.Security.Claims;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Tournaments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DartForge.Api.Controllers;

[Authorize]
[Route("api/tournaments")]
[ApiController]
public class TournamentController : ControllerBase
{
    private readonly ITournamentService _tournamentService;

    public TournamentController(ITournamentService tournamentService)
    {
        _tournamentService = tournamentService;
    }

    private string GetCurrentOwnerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("Benutzer ist nicht authentifiziert.");
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<TournamentDto>>> GetAll(
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var tournaments = await _tournamentService.GetAllAsync(userId, cancellationToken);
        return Ok(tournaments);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TournamentDetailDto>> GetById(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var tournament = await _tournamentService.GetByIdAsync(id, userId, cancellationToken);
        if (tournament is null)
        {
            return NotFound(new { message = "Turnier nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(tournament);
    }

    [HttpPost]
    public async Task<ActionResult<TournamentDto>> Create(
        [FromBody] CreateTournamentDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        try
        {
            var created = await _tournamentService.CreateAsync(dto, userId, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TournamentDto>> Update(
        [FromRoute] int id,
        [FromBody] UpdateTournamentDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        try
        {
            var updated = await _tournamentService.UpdateAsync(id, dto, userId, cancellationToken);
            if (updated is null)
            {
                return NotFound(new { message = "Turnier nicht gefunden oder Zugriff verweigert." });
            }

            return Ok(updated);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var deleted = await _tournamentService.DeleteAsync(id, userId, cancellationToken);
        if (!deleted)
        {
            return NotFound(new { message = "Turnier nicht gefunden oder Zugriff verweigert." });
        }

        return NoContent();
    }
}
