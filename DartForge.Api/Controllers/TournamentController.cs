using System.Security.Claims;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Groups;
using DartForge.Contracts.MatchMaker;
using DartForge.Contracts.TournamentPlayers;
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

    [HttpGet("{id:int}/players")]
    public async Task<ActionResult<IEnumerable<TournamentPlayerDto>>> GetPlayers(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var players = await _tournamentService.GetPlayersAsync(id, userId, cancellationToken);
        if (players is null)
        {
            return NotFound(new { message = "Turnier nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(players);
    }

    [HttpGet("{id:int}/groups")]
    public async Task<ActionResult<IEnumerable<GroupDto>>> GetGroups(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var groups = await _tournamentService.GetGroupsAsync(id, userId, cancellationToken);
        if (groups is null)
        {
            return NotFound(new { message = "Turnier nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(groups);
    }

    [HttpGet("{id:int}/configs")]
    public async Task<ActionResult<IEnumerable<TournamentConfigDto>>> GetConfigs(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var configs = await _tournamentService.GetConfigsAsync(id, userId, cancellationToken);
        if (configs is null)
        {
            return NotFound(new { message = "Turnier nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(configs);
    }

    [HttpPost("{id:int}/configs")]
    public async Task<ActionResult<TournamentConfigDto>> AddConfig(
        [FromRoute] int id,
        [FromBody] CreateTournamentConfigDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var created = await _tournamentService.AddConfigAsync(id, dto, userId, cancellationToken);
        if (created is null)
        {
            return NotFound(new { message = "Turnier nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(created);
    }

    [HttpPost("{id:int}/generate-groups")]
    public async Task<IActionResult> GenerateGroups(
        [FromRoute] int id,
        [FromBody] GenerateGroupsDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        try
        {
            var found = await _tournamentService.GenerateGroupsAsync(id, dto, userId, cancellationToken);
            if (!found)
            {
                return NotFound(new { message = "Turnier nicht gefunden oder Zugriff verweigert." });
            }

            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/manual-groups")]
    public async Task<IActionResult> SaveManualGroups(
        [FromRoute] int id,
        [FromBody] ManualGroupSetupDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        try
        {
            var found = await _tournamentService.SaveManualGroupsAsync(id, dto, userId, cancellationToken);
            if (!found)
            {
                return NotFound(new { message = "Turnier nicht gefunden oder Zugriff verweigert." });
            }

            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/generate-knockout")]
    public async Task<IActionResult> GenerateKnockout(
        [FromRoute] int id,
        [FromBody] GenerateGroupsDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        try
        {
            var found = await _tournamentService.GenerateKnockoutAsync(id, dto, userId, cancellationToken);
            if (!found)
            {
                return NotFound(new { message = "Turnier nicht gefunden oder Zugriff verweigert." });
            }

            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
