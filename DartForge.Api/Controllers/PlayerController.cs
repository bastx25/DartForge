using System.Security.Claims;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Players;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DartForge.Api.Controllers;

[Authorize]
[Route("api/players")]
[ApiController]
public class PlayerController : ControllerBase
{
    private readonly IPlayerService _playerService;

    public PlayerController(IPlayerService playerService)
    {
        _playerService = playerService;
    }

    private string GetCurrentOwnerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("Benutzer ist nicht authentifiziert.");
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<PlayerDto>>> GetAllPlayers(
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var players = await _playerService.GetAllAsync(userId, cancellationToken);
        return Ok(players);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PlayerDto>> GetPlayerById(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var player = await _playerService.GetByIdAsync(id, userId, cancellationToken);
        if (player is null)
        {
            return NotFound(new { message = "Spieler nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(player);
    }

    [HttpPost]
    public async Task<ActionResult<PlayerDto>> CreatePlayer(
        [FromBody] CreatePlayerDto playerDto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        try
        {
            var createdPlayer = await _playerService.CreateAsync(playerDto, userId, cancellationToken);
            return Ok(createdPlayer);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdatePlayer(
        [FromRoute] int id,
        [FromBody] UpdatePlayerDto playerDto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        try
        {
            var updatedPlayer = await _playerService.UpdateAsync(id, playerDto, userId, cancellationToken);
            if (updatedPlayer is null)
            {
                return NotFound(new { message = "Spieler nicht gefunden oder Zugriff verweigert." });
            }

            return Ok(updatedPlayer);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeletePlayer(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        try
        {
            var success = await _playerService.DeleteAsync(id, userId, cancellationToken);
            if (!success)
            {
                return BadRequest("Spieler konnte nicht gelöscht werden! Ist der Spieler noch in einem Turnier?");
            }
        }
        catch (DbUpdateException)
        {
            return BadRequest("Spieler konnte nicht gelöscht werden! Ist der Spieler noch in einem Turnier?");
        }

        return NoContent();
    }
}
