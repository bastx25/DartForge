using DartForge.Contracts.Groups;
using DartForge.Contracts.Matches;
using DartForge.Contracts.Public;
using DartForge.Contracts.Tournaments;

namespace DartForge.Api.Interfaces
{
    public interface IPublicTournamentService
    {
        Task<PublicTournamentDto?> GetTournamentByCodeAsync(string code);
        Task<PublicTournamentDto?> GetTournamentByIdAsync(int id);
        Task<IEnumerable<TournamentDto>> GetActivePublicTournamentsAsync();
        Task<IReadOnlyList<MatchDto>?> GetGroupMatchesAsync(string code, int groupId, CancellationToken cancellationToken = default);
        Task<GroupStandingsDto?> GetGroupStandingsAsync(string code, int groupId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<MatchDto>?> GetBracketMatchesAsync(string code, int bracketId, CancellationToken cancellationToken = default);
    }
}
