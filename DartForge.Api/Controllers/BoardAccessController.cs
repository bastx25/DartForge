using DartForge.Api.Interfaces;
using DartForge.Contracts.Boards;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DartForge.Api.Controllers;

// Public endpoints used by the QR code on a dart board.
[AllowAnonymous]
[Route("api/board-access")]
[ApiController]
public class BoardAccessController : ControllerBase
{
    private readonly IBoardAccessService _boardAccessService;

    public BoardAccessController(IBoardAccessService boardAccessService)
    {
        _boardAccessService = boardAccessService;
    }

    [HttpGet("boards")]
    [HttpGet("/api/public/boards")]
    public async Task<ActionResult<IEnumerable<PublicBoardDto>>> GetAllPublicBoards(
        CancellationToken cancellationToken = default)
    {
        var result = await _boardAccessService.GetAllPublicBoardsAsync(cancellationToken);
        return Ok(result);
    }

    [HttpGet("boards/{boardId:int}")]
    public async Task<ActionResult<BoardDto>> GetBoard(
        [FromRoute] int boardId,
        CancellationToken cancellationToken = default)
    {
        var board = await _boardAccessService.GetBoardAsync(boardId, cancellationToken);
        if (board is null)
        {
            return NotFound();
        }

        return Ok(board);
    }

    [HttpGet("boards/{boardId:int}/matches")]
    public async Task<ActionResult<IEnumerable<BoardMatchDto>>> GetBoardMatches(
        [FromRoute] int boardId,
        CancellationToken cancellationToken = default)
    {
        var matches = await _boardAccessService.GetBoardMatchesAsync(boardId, cancellationToken);
        if (matches is null)
        {
            return NotFound();
        }

        return Ok(matches);
    }

    [HttpPost("boards/{boardId:int}/matches/{matchId:int}/start")]
    public async Task<ActionResult<BoardMatchDto>> StartMatch(
        [FromRoute] int boardId,
        [FromRoute] int matchId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _boardAccessService.StartMatchAsync(boardId, matchId, cancellationToken);
            if (result is null)
            {
                return NotFound();
            }

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPost("boards/{boardId:int}/matches/{matchId:int}/finish")]
    public async Task<ActionResult<BoardMatchDto>> FinishMatch(
        [FromRoute] int boardId,
        [FromRoute] int matchId,
        [FromBody] FinishBoardMatchDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _boardAccessService.FinishMatchAsync(boardId, matchId, dto, cancellationToken);
            if (result is null)
            {
                return NotFound();
            }

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}
