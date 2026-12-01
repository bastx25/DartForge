using System.Security.Claims;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Locations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DartForge.Api.Controllers;

[Authorize]
[Route("api/locations")]
[ApiController]
public class LocationController : ControllerBase
{
    private readonly ILocationService _locationService;

    public LocationController(ILocationService locationService)
    {
        _locationService = locationService;
    }

    private string GetCurrentOwnerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("Benutzer ist nicht authentifiziert.");
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<LocationDto>>> GetAll(
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var locations = await _locationService.GetAllAsync(userId, cancellationToken);
        return Ok(locations);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<LocationDto>> GetById(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var location = await _locationService.GetByIdAsync(id, userId, cancellationToken);
        if (location is null)
        {
            return NotFound(new { message = "Austragungsort nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(location);
    }

    [HttpPost]
    public async Task<ActionResult<LocationDto>> Create(
        [FromBody] CreateLocationDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var created = await _locationService.CreateAsync(dto, userId, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        [FromRoute] int id,
        [FromBody] UpdateLocationDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var updated = await _locationService.UpdateAsync(id, dto, userId, cancellationToken);
        if (updated is null)
        {
            return NotFound(new { message = "Austragungsort nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        try
        {
            var deleted = await _locationService.DeleteAsync(id, userId, cancellationToken);
            if (!deleted)
            {
                return NotFound(new { message = "Austragungsort nicht gefunden oder Zugriff verweigert." });
            }

            return NoContent();
        }
        catch (DbUpdateException)
        {
            return BadRequest(new { message = "Austragungsort konnte nicht gelöscht werden. Wird er noch von einem Turnier oder Dartboard verwendet?" });
        }
    }
}
