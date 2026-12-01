using DartForge.Contracts.Matches;

namespace DartForge.Api.Interfaces;

public interface IGroupService
{
    Task<IReadOnlyList<MatchDto>> GetMatchesByGroupIdAsync(int groupId, CancellationToken cancellationToken = default);
}
