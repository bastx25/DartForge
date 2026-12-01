using System.Security.Claims;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Boards;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DartForge.Api.Controllers;

[Authorize]
[Route("api/boards")]
[ApiController]
public class BoardController : ControllerBase
{
    private readonly IBoardService _boardService;

    public BoardController(IBoardService boardService)
    {
        _boardService = boardService;
    }

    private string GetCurrentOwnerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("Benutzer ist nicht authentifiziert.");
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<BoardDto>>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var boards = await _boardService.GetAllByOwnerAsync(userId, cancellationToken);
        return Ok(boards);
    }

    [HttpGet("location/{locationId:int}")]
    public async Task<ActionResult<IEnumerable<BoardDto>>> GetByLocation(
        [FromRoute] int locationId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var boards = await _boardService.GetByLocationAsync(locationId, userId, cancellationToken);
        if (boards is null)
        {
            return NotFound(new { message = "Austragungsort nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(boards);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BoardDto>> GetById(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        var board = await _boardService.GetByIdAsync(id, userId, cancellationToken);
        if (board is null)
        {
            return NotFound(new { message = "Board nicht gefunden oder Zugriff verweigert." });
        }

        return Ok(board);
    }

    [HttpPost]
    public async Task<ActionResult<BoardDto>> Create(
        [FromBody] CreateBoardDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        try
        {
            var created = await _boardService.CreateAsync(dto, userId, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        [FromRoute] int id,
        [FromBody] UpdateBoardDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentOwnerId();
        try
        {
            var updated = await _boardService.UpdateAsync(id, dto, userId, cancellationToken);
            if (updated is null)
            {
                return NotFound(new { message = "Board nicht gefunden oder Zugriff verweigert." });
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
        var deleted = await _boardService.DeleteAsync(id, userId, cancellationToken);
        if (!deleted)
        {
            return NotFound(new { message = "Board nicht gefunden oder Zugriff verweigert." });
        }

        return NoContent();
    }
}
