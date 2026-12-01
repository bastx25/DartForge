using DartForge.Contracts.Boards;
using DartForge.EF.Models;

namespace DartForge.Api.Interfaces
{
    public interface IBoardService
    {
        Task SetBoards(List<Group> groups, DateTimeOffset startTime, int matchDuration, int breakMinutes, string? userId = null);
        Task SetBoards(List<Bracket> brackets, DateTimeOffset startTime, int matchDuration, int breakMinutes, string? userId = null);
        Task<List<Board>> GetActiveBoards(string? userId = null);

        Task<IReadOnlyList<BoardDto>> GetAllByOwnerAsync(string ownerId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<BoardDto>?> GetByLocationAsync(int locationId, string ownerId, CancellationToken cancellationToken = default);
        Task<BoardDto?> GetByIdAsync(int id, string ownerId, CancellationToken cancellationToken = default);
        Task<BoardDto> CreateAsync(CreateBoardDto dto, string ownerId, CancellationToken cancellationToken = default);
        Task<BoardDto?> UpdateAsync(int id, UpdateBoardDto dto, string ownerId, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(int id, string ownerId, CancellationToken cancellationToken = default);
    }
}
