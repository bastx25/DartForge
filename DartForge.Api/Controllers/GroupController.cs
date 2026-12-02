using DartForge.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DartForge.Api.Controllers;

[AllowAnonymous]
[Route("api/groups")]
[ApiController]
public class GroupController : ControllerBase
{
    private readonly IGroupService _groupService;

    public GroupController(IGroupService groupService)
    {
        _groupService = groupService;
    }

    [HttpGet("{id:int}/matches")]
    public async Task<IActionResult> GetMatchesByGroupId(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var matches = await _groupService.GetMatchesByGroupIdAsync(id, cancellationToken);
            return Ok(matches);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("{id:int}/standings")]
    public async Task<IActionResult> GetStandingsByGroupId(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var standings = await _groupService.GetGroupStandingsAsync(id, cancellationToken);
        if (standings is null)
        {
            return NotFound(new { message = "Gruppe nicht gefunden." });
        }

        return Ok(standings);
    }
}
