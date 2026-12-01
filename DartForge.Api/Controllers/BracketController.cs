using System.Security.Claims;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Brackets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DartForge.Api.Controllers;

[Authorize]
[Route("api/brackets")]
[ApiController]
public class BracketController : ControllerBase
{
    private readonly IBracketService _bracketService;

    public BracketController(IBracketService bracketService)
    {
        _bracketService = bracketService;
    }

    private string GetCurrentOwnerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("Benutzer ist nicht authentifiziert.");
    }

    [HttpGet("tournament/{tournamentId:int}")]
    public async Task<ActionResult<IEnumerable<BracketDto>>> GetByTournament(
        [FromRoute] int tournamentId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var brackets = await _bracketService.GetByTournamentAsync(tournamentId, userId, cancellationToken);
        if (brackets is null)
        {
            return NotFound(new { message = "Turnier nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(brackets);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BracketDto>> GetById(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var bracket = await _bracketService.GetByIdAsync(id, userId, cancellationToken);
        if (bracket is null)
        {
            return NotFound(new { message = "Bracket nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(bracket);
    }

    [HttpPost]
    public async Task<ActionResult<BracketDto>> Create(
        [FromBody] CreateBracketDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var created = await _bracketService.CreateAsync(dto, userId, cancellationToken);
        if (created is null)
        {
            return NotFound(new { message = "Turnier nicht gefunden oder Zugriff verweigert." });
        }

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        [FromRoute] int id,
        [FromBody] UpdateBracketDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var updated = await _bracketService.UpdateAsync(id, dto, userId, cancellationToken);
        if (!updated)
        {
            return NotFound(new { message = "Bracket nicht gefunden oder Zugriff verweigert." });
        }

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var deleted = await _bracketService.DeleteAsync(id, userId, cancellationToken);
        if (!deleted)
        {
            return NotFound(new { message = "Bracket nicht gefunden oder Zugriff verweigert." });
        }

        return NoContent();
    }

    [AllowAnonymous]
    [HttpGet("{id:int}/matches")]
    public async Task<IActionResult> GetMatchesByBracketId(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var matches = await _bracketService.GetMatchesByBracketIdAsync(id, cancellationToken);
            return Ok(matches);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }
}
