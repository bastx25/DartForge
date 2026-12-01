using DartForge.Contracts.Brackets;
using DartForge.Contracts.Matches;

namespace DartForge.Api.Interfaces;

public interface IBracketService
{
    Task<IReadOnlyList<BracketDto>?> GetByTournamentAsync(int tournamentId, string ownerId, CancellationToken cancellationToken = default);
    Task<BracketDto?> GetByIdAsync(int id, string ownerId, CancellationToken cancellationToken = default);
    Task<BracketDto?> CreateAsync(CreateBracketDto dto, string ownerId, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(int id, UpdateBracketDto dto, string ownerId, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, string ownerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MatchDto>> GetMatchesByBracketIdAsync(int bracketId, CancellationToken cancellationToken = default);
}
