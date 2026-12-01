using DartForge.Contracts.Boards;

namespace DartForge.Api.Interfaces;

public interface IBoardAccessService
{
    Task<IReadOnlyList<PublicBoardDto>> GetAllPublicBoardsAsync(CancellationToken cancellationToken = default);
    Task<BoardDto?> GetBoardAsync(int boardId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BoardMatchDto>?> GetBoardMatchesAsync(int boardId, CancellationToken cancellationToken = default);
    Task<BoardMatchDto?> StartMatchAsync(int boardId, int matchId, CancellationToken cancellationToken = default);
    Task<BoardMatchDto?> FinishMatchAsync(int boardId, int matchId, FinishBoardMatchDto dto, CancellationToken cancellationToken = default);
}
