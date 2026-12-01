using DartForge.Contracts.Matches;

namespace DartForge.Api.Interfaces;

public interface IMatchService
{
    Task<IReadOnlyList<MatchDto>?> GetByBracketIdAsync(int bracketId, string ownerId, CancellationToken cancellationToken = default);
    Task<MatchDto?> GetByIdAsync(int id, string ownerId, CancellationToken cancellationToken = default);
    Task<MatchDto> CreateAsync(CreateMatchDto dto, string ownerId, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(int id, UpdateMatchDto dto, string ownerId, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, string ownerId, CancellationToken cancellationToken = default);
}
