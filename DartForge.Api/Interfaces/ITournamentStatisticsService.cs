using DartForge.Contracts.Statistics;

namespace DartForge.Api.Interfaces;

public interface ITournamentStatisticsService
{
    Task<TournamentStatisticsDto?> GetTournamentStatisticsAsync(
        int tournamentId,
        string ownerId,
        CancellationToken cancellationToken = default);

    Task<GroupStatisticsDto?> GetGroupStatisticsAsync(
        int tournamentId,
        int groupId,
        string ownerId,
        CancellationToken cancellationToken = default);

    Task<BracketStatisticsDto?> GetBracketStatisticsAsync(
        int tournamentId,
        int bracketId,
        string ownerId,
        CancellationToken cancellationToken = default);
}
