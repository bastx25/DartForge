using DartForge.Contracts.Groups;
using DartForge.EF.Models;

namespace DartForge.Api.Interfaces;

public interface IGroupEvaluationService
{
    bool IsTiebreakerGroup(Group group);

    IReadOnlyList<GroupEvaluationResult> EvaluateTournamentGroups(
        IEnumerable<Group> allTournamentGroups,
        IEnumerable<Match>? allGroupMatches = null,
        int? fallbackQualifiersPerGroup = null);

    GroupEvaluationResult? EvaluateSingleGroup(
        Group targetGroup,
        IEnumerable<Group> allTournamentGroups,
        IEnumerable<Match>? allGroupMatches = null,
        int? fallbackQualifiersPerGroup = null);

    GroupStandingsDto ToGroupStandingsDto(GroupEvaluationResult evaluation);

    Task<GroupStandingsDto?> GetGroupStandingsAsync(
        int groupId,
        CancellationToken cancellationToken = default);
}

public sealed record GroupEvaluationResult(
    Group Group,
    int EffectiveQualifiersPerGroup,
    bool IsTiebreaker,
    int TotalRegularMatches,
    int CompletedRegularMatches,
    int OpenRegularMatches,
    bool HasOpenRegularMatches,
    bool HasPendingTiebreaker,
    bool NeedsNewTiebreaker,
    bool TiebreakerRequired,
    string? TiebreakerStatusLabel,
    int RemainingSlotsForNewTiebreaker,
    IReadOnlyList<TournamentPlayer> PlayersForNewTiebreaker,
    IReadOnlyList<Group> LinkedTiebreakerGroups,
    IReadOnlyList<EvaluatedGroupPlayer> Standings,
    IReadOnlyList<TournamentPlayer> QualifiedPlayersForKnockout)
{
    public bool IsQualificationSettled =>
        !HasOpenRegularMatches && !HasPendingTiebreaker && !NeedsNewTiebreaker;
}

public sealed record EvaluatedGroupPlayer(
    int Rank,
    TournamentPlayer TournamentPlayer,
    int MatchesPlayed,
    int OpenMatches,
    int Wins,
    int Losses,
    double WinRate,
    int LegsWon,
    int LegsLost,
    int LegDifference,
    bool IsQualifiedForKnockout,
    bool IsTiedAtCutoff,
    bool ResolvedViaTiebreaker);
