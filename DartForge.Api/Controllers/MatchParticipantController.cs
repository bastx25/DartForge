using System.Security.Claims;
using DartForge.Api.Interfaces;
using DartForge.Contracts.MatchParticipants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DartForge.Api.Controllers;

[Authorize]
[Route("api/matchparticipants")]
[ApiController]
public class MatchParticipantController : ControllerBase
{
    private readonly IMatchParticipantService _participantService;

    public MatchParticipantController(IMatchParticipantService participantService)
    {
        _participantService = participantService;
    }

    private string GetCurrentOwnerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("Benutzer ist nicht authentifiziert.");
    }

    [HttpGet("match/{matchId:int}")]
    public async Task<ActionResult<IEnumerable<MatchParticipantDto>>> GetByMatchId(
        [FromRoute] int matchId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var participants = await _participantService.GetByMatchIdAsync(matchId, userId, cancellationToken);
        if (participants is null)
        {
            return NotFound(new { message = "Match nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(participants);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MatchParticipantDto>> GetById(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var (found, hasAccess, participant) = await _participantService.GetByIdAsync(id, userId, cancellationToken);
        if (!found)
        {
            return NotFound();
        }

        if (!hasAccess)
        {
            return NotFound(new { message = "Teilnehmer nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(participant);
    }

    [HttpPost]
    public async Task<ActionResult<MatchParticipantDto>> Create(
        [FromBody] CreateMatchParticipantDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var createdParticipant = await _participantService.CreateAsync(dto, userId, cancellationToken);
        if (createdParticipant is null)
        {
            return NotFound(new { message = "Match nicht gefunden oder Zugriff verweigert." });
        }

        return CreatedAtAction(
            nameof(GetById),
            new { id = createdParticipant.Id },
            createdParticipant);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        [FromRoute] int id,
        [FromBody] UpdateMatchParticipantDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var (found, hasAccess) = await _participantService.UpdateAsync(id, dto, userId, cancellationToken);
        if (!found)
        {
            return NotFound();
        }

        if (!hasAccess)
        {
            return NotFound(new { message = "Match nicht gefunden oder Zugriff verweigert." });
        }

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var (found, hasAccess) = await _participantService.DeleteAsync(id, userId, cancellationToken);
        if (!found)
        {
            return NotFound();
        }

        if (!hasAccess)
        {
            return NotFound(new { message = "Match nicht gefunden oder Zugriff verweigert." });
        }

        return NoContent();
    }
}
