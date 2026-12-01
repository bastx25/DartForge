using System.Security.Claims;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Matches;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DartForge.Api.Controllers;

[Authorize]
[Route("api/matches")]
[ApiController]
public class MatchController : ControllerBase
{
    private readonly IMatchService _matchService;

    public MatchController(IMatchService matchService)
    {
        _matchService = matchService;
    }

    private string GetCurrentOwnerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("Benutzer ist nicht authentifiziert.");
    }

    [HttpGet("bracket/{bracketId:int}")]
    public async Task<ActionResult<IEnumerable<MatchDto>>> GetByBracketId(
        [FromRoute] int bracketId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var matches = await _matchService.GetByBracketIdAsync(bracketId, userId, cancellationToken);
        if (matches is null)
        {
            return NotFound(new { message = "Runde nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(matches);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MatchDto>> GetById(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var match = await _matchService.GetByIdAsync(id, userId, cancellationToken);
        if (match is null)
        {
            return NotFound(new { message = "Match nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(match);
    }

    [HttpPost]
    public async Task<ActionResult<MatchDto>> Create(
        [FromBody] CreateMatchDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        try
        {
            var createdMatch = await _matchService.CreateAsync(dto, userId, cancellationToken);
            return CreatedAtAction(
                nameof(GetById),
                new { id = createdMatch.Id },
                createdMatch);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        [FromRoute] int id,
        [FromBody] UpdateMatchDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        try
        {
            var updated = await _matchService.UpdateAsync(id, dto, userId, cancellationToken);
            if (!updated)
            {
                return NotFound(new { message = "Match nicht gefunden oder Zugriff verweigert." });
            }

            return NoContent();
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
        var deleted = await _matchService.DeleteAsync(id, userId, cancellationToken);
        if (!deleted)
        {
            return NotFound(new { message = "Match nicht gefunden oder Zugriff verweigert." });
        }

        return NoContent();
    }
}
