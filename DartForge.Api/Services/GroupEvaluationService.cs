using DartForge.Api.Infrastructure;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Groups;
using DartForge.EF.Models;
using DartForge.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace DartForge.Api.Services;

public class GroupEvaluationService : IGroupEvaluationService
{
    private readonly IUnitOfWork _uow;

    public GroupEvaluationService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public bool IsTiebreakerGroup(Group group) =>
        group.IsTiebreaker ||
        group.Name.Contains(MatchStatus.Tiebreaker.ToString(), StringComparison.OrdinalIgnoreCase);

    public IReadOnlyList<GroupEvaluationResult> EvaluateTournamentGroups(
        IEnumerable<Group> allTournamentGroups,
        IEnumerable<Match>? allGroupMatches = null,
        int? fallbackQualifiersPerGroup = null)
    {
        var groupList = allTournamentGroups.ToList();
        var matchesByGroupId = BuildMatchesLookup(groupList, allGroupMatches);

        var regularGroups = groupList
            .Where(g => !IsTiebreakerGroup(g))
            .OrderBy(g => g.Sequence)
            .ThenBy(g => g.Id)
            .ToList();

        var tiebreakerGroups = groupList
            .Where(IsTiebreakerGroup)
            .OrderBy(g => g.Sequence)
            .ThenBy(g => g.Id)
            .ToList();

        var results = new List<GroupEvaluationResult>(regularGroups.Count);
        foreach (var group in regularGroups)
        {
            var linkedTiebreakers = GetLinkedTiebreakerGroups(group, tiebreakerGroups);
            results.Add(EvaluateRegularGroup(
                group,
                linkedTiebreakers,
                matchesByGroupId,
                fallbackQualifiersPerGroup));
        }

        return results;
    }

    public GroupEvaluationResult? EvaluateSingleGroup(
        Group targetGroup,
        IEnumerable<Group> allTournamentGroups,
        IEnumerable<Match>? allGroupMatches = null,
        int? fallbackQualifiersPerGroup = null)
    {
        ArgumentNullException.ThrowIfNull(targetGroup);

        var groupList = allTournamentGroups.ToList();
        var matchesByGroupId = BuildMatchesLookup(groupList, allGroupMatches);

        if (IsTiebreakerGroup(targetGroup))
        {
            return EvaluateStandaloneTiebreakerGroup(
                targetGroup,
                matchesByGroupId[targetGroup.Id].ToList(),
                fallbackQualifiersPerGroup);
        }

        var tiebreakerGroups = groupList
            .Where(IsTiebreakerGroup)
            .OrderBy(g => g.Sequence)
            .ThenBy(g => g.Id)
            .ToList();

        var linkedTiebreakers = GetLinkedTiebreakerGroups(targetGroup, tiebreakerGroups);

        return EvaluateRegularGroup(
            targetGroup,
            linkedTiebreakers,
            matchesByGroupId,
            fallbackQualifiersPerGroup);
    }

    public GroupStandingsDto ToGroupStandingsDto(GroupEvaluationResult evaluation)
    {
        ArgumentNullException.ThrowIfNull(evaluation);

        var group = evaluation.Group;

        return new GroupStandingsDto
        {
            GroupId = group.Id,
            TournamentId = group.TournamentId,
            GroupName = group.Name,
            Sequence = group.Sequence,
            QualifiersPerGroup = evaluation.EffectiveQualifiersPerGroup,
            IsTiebreaker = evaluation.IsTiebreaker,
            SourceGroupId = group.SourceGroupId,
            SourceGroupName = group.SourceGroup?.Name,
            TotalMatches = evaluation.TotalRegularMatches,
            CompletedMatches = evaluation.CompletedRegularMatches,
            OpenMatches = evaluation.OpenRegularMatches,
            HasOpenRegularMatches = evaluation.HasOpenRegularMatches,
            TiebreakerRequired = evaluation.TiebreakerRequired,
            HasPendingTiebreaker = evaluation.HasPendingTiebreaker,
            TiebreakerStatusLabel = evaluation.TiebreakerStatusLabel,
            TiebreakerGroupIds = evaluation.LinkedTiebreakerGroups.Select(g => g.Id).ToList(),
            Standings = evaluation.Standings.Select(row => new GroupStandingEntryDto
            {
                Rank = row.Rank,
                TournamentPlayerId = row.TournamentPlayer.Id,
                PlayerId = row.TournamentPlayer.PlayerId,
                PlayerName = FormatPlayerName(row.TournamentPlayer.Player, row.TournamentPlayer.PlayerId),
                Nickname = row.TournamentPlayer.Player?.Nickname,
                MatchesPlayed = row.MatchesPlayed,
                OpenMatches = row.OpenMatches,
                Wins = row.Wins,
                Losses = row.Losses,
                WinRate = row.WinRate,
                LegsWon = row.LegsWon,
                LegsLost = row.LegsLost,
                LegDifference = row.LegDifference,
                IsQualifiedForKnockout = row.IsQualifiedForKnockout,
                IsTiedAtCutoff = row.IsTiedAtCutoff,
                ResolvedViaTiebreaker = row.ResolvedViaTiebreaker
            }).ToList()
        };
    }

    public async Task<GroupStandingsDto?> GetGroupStandingsAsync(
        int groupId,
        CancellationToken cancellationToken = default)
    {
        var targetGroups = await _uow.Repository<Group>().GetAllAsync(
            include: q => q
                .Include(g => g.SourceGroup)
                .Include(g => g.Tournament)
                    .ThenInclude(t => t.Configurations),
            predicate: g => g.Id == groupId,
            take: 1,
            splitQuery: true,
            cancellationToken: cancellationToken,
            asNoTracking: true);

        var targetGroup = targetGroups.FirstOrDefault();
        if (targetGroup is null)
        {
            return null;
        }

        var tournamentGroups = await _uow.Repository<Group>().GetAllAsync(
            include: q => q
                .Include(g => g.SourceGroup)
                .Include(g => g.TournamentPlayers)
                    .ThenInclude(tp => tp.Player),
            predicate: g => g.TournamentId == targetGroup.TournamentId,
            splitQuery: true,
            cancellationToken: cancellationToken,
            asNoTracking: true);

        var groupIds = tournamentGroups.Select(g => g.Id).ToList();
        var matches = await _uow.Repository<Match>().GetAllAsync(
            include: q => q
                .Include(m => m.Participants)
                    .ThenInclude(p => p.TournamentPlayer)
                        .ThenInclude(tp => tp.Player),
            predicate: m => m.GroupId.HasValue && groupIds.Contains(m.GroupId.Value),
            splitQuery: true,
            cancellationToken: cancellationToken,
            asNoTracking: true);

        var resolvedTarget = tournamentGroups.FirstOrDefault(g => g.Id == groupId) ?? targetGroup;
        var fallbackQualifiers = targetGroup.Tournament?.Configurations
            .OrderByDescending(c => c.VersionNr)
            .Select(c => (int?)c.QualifiersPerGroup)
            .FirstOrDefault();

        var evaluation = EvaluateSingleGroup(
            resolvedTarget,
            tournamentGroups,
            matches,
            fallbackQualifiers);

        return evaluation is null ? null : ToGroupStandingsDto(evaluation);
    }

    private static List<Group> GetLinkedTiebreakerGroups(
        Group sourceGroup,
        IReadOnlyCollection<Group> tiebreakerGroups)
    {
        return tiebreakerGroups
            .Where(tb =>
                tb.SourceGroupId == sourceGroup.Id ||
                (!tb.SourceGroupId.HasValue &&
                 string.Equals(tb.Name, $"Tiebreaker {sourceGroup.Name}", StringComparison.OrdinalIgnoreCase)))
            .OrderBy(tb => tb.Sequence)
            .ThenBy(tb => tb.Id)
            .ToList();
    }

    private GroupEvaluationResult EvaluateRegularGroup(
        Group group,
        List<Group> linkedTiebreakers,
        ILookup<int, Match> matchesByGroupId,
        int? fallbackQualifiersPerGroup)
    {
        var effectiveQualifiers = group.QualifiersPerGroup > 0
            ? group.QualifiersPerGroup
            : Math.Max(1, fallbackQualifiersPerGroup ?? 1);

        var groupMatches = matchesByGroupId[group.Id].ToList();
        var groupPlayers = CollectGroupPlayers(group, groupMatches);

        var totalRegular = groupMatches.Count(m => !IsByeMatch(m) && m.Status != MatchStatus.Cancelled);
        var completedRegular = groupMatches.Count(m => !IsByeMatch(m) && m.Status == MatchStatus.Completed);
        var openRegular = groupMatches.Count(m =>
            !IsByeMatch(m) &&
            m.Status != MatchStatus.Completed &&
            m.Status != MatchStatus.Cancelled);
        var hasOpenRegularMatches = openRegular > 0;

        var baseStats = ComputePlayerStats(groupPlayers, groupMatches)
            .OrderByDescending(s => s.Wins)
            .ThenByDescending(s => s.LegDifference)
            .ThenByDescending(s => s.LegsWon)
            .ThenBy(s => s.TournamentPlayer.Id)
            .ToList();

        var qualifiedIds = new HashSet<int>();
        var tiedAtCutoffIds = new HashSet<int>();
        var resolvedViaTiebreakerIds = new HashSet<int>();
        var tiebreakerOutcomesByPlayerId = new Dictionary<int, List<TiebreakerRoundScore>>();

        bool hasPendingTiebreaker = false;
        bool needsNewTiebreaker = false;
        int remainingSlotsForNewTiebreaker = 0;
        var playersForNewTiebreaker = new List<TournamentPlayer>();

        if (baseStats.Count > 0 && effectiveQualifiers > 0)
        {
            if (baseStats.Count <= effectiveQualifiers)
            {
                foreach (var player in baseStats)
                {
                    qualifiedIds.Add(player.TournamentPlayer.Id);
                }
            }
            else
            {
                var cutoffPlayer = baseStats[effectiveQualifiers - 1];
                var fixedQualified = baseStats
                    .Where(p => IsStrictlyBetter(p, cutoffPlayer))
                    .ToList();

                foreach (var player in fixedQualified)
                {
                    qualifiedIds.Add(player.TournamentPlayer.Id);
                }

                var tiedPlayers = baseStats
                    .Where(p => IsEqualScore(p, cutoffPlayer))
                    .ToList();

                var remainingSlots = effectiveQualifiers - fixedQualified.Count;

                if (tiedPlayers.Count <= remainingSlots)
                {
                    foreach (var player in tiedPlayers)
                    {
                        qualifiedIds.Add(player.TournamentPlayer.Id);
                    }
                }
                else
                {
                    // Resolve tied players at the cutoff using linked tiebreaker groups only.
                    var currentCandidates = tiedPlayers
                        .Select(p => p.TournamentPlayer)
                        .ToList();
                    var currentSlots = remainingSlots;

                    for (var roundIdx = 0; roundIdx < linkedTiebreakers.Count; roundIdx++)
                    {
                        var tbGroup = linkedTiebreakers[roundIdx];
                        var tbMatches = matchesByGroupId[tbGroup.Id].ToList();

                        var tbHasOpen = tbMatches.Count == 0 || tbMatches.Any(m =>
                            !IsByeMatch(m) &&
                            m.Status != MatchStatus.Completed &&
                            m.Status != MatchStatus.Cancelled);

                        if (tbHasOpen)
                        {
                            hasPendingTiebreaker = true;
                            break;
                        }

                        var candidateIdSet = currentCandidates.Select(c => c.Id).ToHashSet();
                        var tbPlayers = CollectGroupPlayers(tbGroup, tbMatches)
                            .Where(tp => candidateIdSet.Contains(tp.Id))
                            .ToList();

                        if (tbPlayers.Count == 0)
                        {
                            tbPlayers = currentCandidates;
                        }

                        var tbStats = ComputePlayerStats(tbPlayers, tbMatches)
                            .OrderByDescending(s => s.Wins)
                            .ThenByDescending(s => s.LegDifference)
                            .ThenByDescending(s => s.LegsWon)
                            .ThenBy(s => s.TournamentPlayer.Id)
                            .ToList();

                        foreach (var tbPlayer in tbStats)
                        {
                            if (!tiebreakerOutcomesByPlayerId.TryGetValue(
                                    tbPlayer.TournamentPlayer.Id,
                                    out var list))
                            {
                                list = new List<TiebreakerRoundScore>();
                                tiebreakerOutcomesByPlayerId[tbPlayer.TournamentPlayer.Id] = list;
                            }

                            list.Add(new TiebreakerRoundScore(
                                roundIdx,
                                tbPlayer.Wins,
                                tbPlayer.LegDifference,
                                tbPlayer.LegsWon));
                        }

                        if (tbStats.Count <= currentSlots)
                        {
                            foreach (var p in tbStats)
                            {
                                qualifiedIds.Add(p.TournamentPlayer.Id);
                                resolvedViaTiebreakerIds.Add(p.TournamentPlayer.Id);
                            }

                            currentCandidates = new List<TournamentPlayer>();
                            currentSlots = 0;
                            break;
                        }

                        var tbCutoff = tbStats[currentSlots - 1];
                        var tbFixed = tbStats.Where(p => IsStrictlyBetter(p, tbCutoff)).ToList();
                        var tbTied = tbStats.Where(p => IsEqualScore(p, tbCutoff)).ToList();
                        var tbRemaining = currentSlots - tbFixed.Count;

                        foreach (var p in tbFixed)
                        {
                            qualifiedIds.Add(p.TournamentPlayer.Id);
                            resolvedViaTiebreakerIds.Add(p.TournamentPlayer.Id);
                        }

                        if (tbTied.Count <= tbRemaining)
                        {
                            foreach (var p in tbTied)
                            {
                                qualifiedIds.Add(p.TournamentPlayer.Id);
                                resolvedViaTiebreakerIds.Add(p.TournamentPlayer.Id);
                            }

                            currentCandidates = new List<TournamentPlayer>();
                            currentSlots = 0;
                            break;
                        }

                        // Still tied after this tiebreaker round -> narrow candidates for next round.
                        currentCandidates = tbTied.Select(p => p.TournamentPlayer).ToList();
                        currentSlots = tbRemaining;
                    }

                    if (currentSlots > 0 && currentCandidates.Count > currentSlots)
                    {
                        foreach (var candidate in currentCandidates)
                        {
                            tiedAtCutoffIds.Add(candidate.Id);
                        }

                        if (!hasPendingTiebreaker)
                        {
                            needsNewTiebreaker = true;
                            playersForNewTiebreaker = currentCandidates;
                            remainingSlotsForNewTiebreaker = currentSlots;
                        }
                    }
                }
            }
        }

        // Order standings by base stats first, then tiebreaker round performance among tied players.
        var orderedStats = baseStats
            .OrderByDescending(s => s.Wins)
            .ThenByDescending(s => s.LegDifference)
            .ThenByDescending(s => s.LegsWon)
            .ThenBy(s => s, Comparer<PlayerScoreAccumulator>.Create((a, b) =>
                CompareTiebreakerScores(
                    tiebreakerOutcomesByPlayerId.GetValueOrDefault(a.TournamentPlayer.Id),
                    tiebreakerOutcomesByPlayerId.GetValueOrDefault(b.TournamentPlayer.Id))))
            .ThenBy(s => s.TournamentPlayer.Id)
            .ToList();

        var standings = new List<EvaluatedGroupPlayer>(orderedStats.Count);
        for (var i = 0; i < orderedStats.Count; i++)
        {
            var current = orderedStats[i];
            int rank;
            if (i == 0)
            {
                rank = 1;
            }
            else
            {
                var prev = orderedStats[i - 1];
                var sameBase = IsEqualScore(current, prev);
                var sameTiebreaker = CompareTiebreakerScores(
                    tiebreakerOutcomesByPlayerId.GetValueOrDefault(current.TournamentPlayer.Id),
                    tiebreakerOutcomesByPlayerId.GetValueOrDefault(prev.TournamentPlayer.Id)) == 0;

                rank = sameBase && sameTiebreaker ? standings[i - 1].Rank : i + 1;
            }

            var tpId = current.TournamentPlayer.Id;
            var isQualified = !hasOpenRegularMatches && totalRegular > 0
                ? qualifiedIds.Contains(tpId)
                : current.TournamentPlayer.IsQualifiedForKnockout;

            standings.Add(new EvaluatedGroupPlayer(
                Rank: rank,
                TournamentPlayer: current.TournamentPlayer,
                MatchesPlayed: current.MatchesPlayed,
                OpenMatches: current.OpenMatches,
                Wins: current.Wins,
                Losses: current.Losses,
                WinRate: current.WinRate,
                LegsWon: current.LegsWon,
                LegsLost: current.LegsLost,
                LegDifference: current.LegDifference,
                IsQualifiedForKnockout: isQualified,
                IsTiedAtCutoff: !hasOpenRegularMatches && tiedAtCutoffIds.Contains(tpId),
                ResolvedViaTiebreaker: resolvedViaTiebreakerIds.Contains(tpId)));
        }

        var qualifiedPlayersForKnockout = orderedStats
            .Where(s => qualifiedIds.Contains(s.TournamentPlayer.Id))
            .Select(s => s.TournamentPlayer)
            .ToList();

        var displayTiebreakerRequired =
            hasPendingTiebreaker || (!hasOpenRegularMatches && needsNewTiebreaker && totalRegular > 0);

        string? statusLabel = null;
        if (hasPendingTiebreaker)
        {
            statusLabel = "Tiebreaker läuft";
        }
        else if (!hasOpenRegularMatches && needsNewTiebreaker && totalRegular > 0)
        {
            statusLabel = "Tiebreaker erforderlich";
        }
        else if (linkedTiebreakers.Count > 0 && !hasOpenRegularMatches)
        {
            statusLabel = "Tiebreaker entschieden";
        }

        return new GroupEvaluationResult(
            Group: group,
            EffectiveQualifiersPerGroup: effectiveQualifiers,
            IsTiebreaker: false,
            TotalRegularMatches: totalRegular,
            CompletedRegularMatches: completedRegular,
            OpenRegularMatches: openRegular,
            HasOpenRegularMatches: hasOpenRegularMatches,
            HasPendingTiebreaker: hasPendingTiebreaker,
            NeedsNewTiebreaker: needsNewTiebreaker,
            TiebreakerRequired: displayTiebreakerRequired,
            TiebreakerStatusLabel: statusLabel,
            RemainingSlotsForNewTiebreaker: remainingSlotsForNewTiebreaker,
            PlayersForNewTiebreaker: playersForNewTiebreaker,
            LinkedTiebreakerGroups: linkedTiebreakers,
            Standings: standings,
            QualifiedPlayersForKnockout: qualifiedPlayersForKnockout);
    }

    private GroupEvaluationResult EvaluateStandaloneTiebreakerGroup(
        Group tbGroup,
        List<Match> tbMatches,
        int? fallbackQualifiersPerGroup)
    {
        var effectiveQualifiers = tbGroup.QualifiersPerGroup > 0
            ? tbGroup.QualifiersPerGroup
            : Math.Max(1, fallbackQualifiersPerGroup ?? 1);

        var players = CollectGroupPlayers(tbGroup, tbMatches);
        var totalMatches = tbMatches.Count(m => !IsByeMatch(m) && m.Status != MatchStatus.Cancelled);
        var completedMatches = tbMatches.Count(m => !IsByeMatch(m) && m.Status == MatchStatus.Completed);
        var openMatches = tbMatches.Count(m =>
            !IsByeMatch(m) &&
            m.Status != MatchStatus.Completed &&
            m.Status != MatchStatus.Cancelled);
        var hasOpen = totalMatches == 0 || openMatches > 0;

        var orderedStats = ComputePlayerStats(players, tbMatches)
            .OrderByDescending(s => s.Wins)
            .ThenByDescending(s => s.LegDifference)
            .ThenByDescending(s => s.LegsWon)
            .ThenBy(s => s.TournamentPlayer.Id)
            .ToList();

        var qualifiedIds = new HashSet<int>();
        var tiedIds = new HashSet<int>();

        if (!hasOpen && orderedStats.Count > 0 && effectiveQualifiers > 0)
        {
            if (orderedStats.Count <= effectiveQualifiers)
            {
                foreach (var p in orderedStats)
                {
                    qualifiedIds.Add(p.TournamentPlayer.Id);
                }
            }
            else
            {
                var cutoff = orderedStats[effectiveQualifiers - 1];
                var fixedQualified = orderedStats.Where(p => IsStrictlyBetter(p, cutoff)).ToList();
                var tied = orderedStats.Where(p => IsEqualScore(p, cutoff)).ToList();
                var remaining = effectiveQualifiers - fixedQualified.Count;

                foreach (var p in fixedQualified)
                {
                    qualifiedIds.Add(p.TournamentPlayer.Id);
                }

                if (tied.Count <= remaining)
                {
                    foreach (var p in tied)
                    {
                        qualifiedIds.Add(p.TournamentPlayer.Id);
                    }
                }
                else
                {
                    foreach (var p in tied)
                    {
                        tiedIds.Add(p.TournamentPlayer.Id);
                    }
                }
            }
        }

        var standings = new List<EvaluatedGroupPlayer>(orderedStats.Count);
        for (var i = 0; i < orderedStats.Count; i++)
        {
            var current = orderedStats[i];
            var rank = i == 0
                ? 1
                : IsEqualScore(current, orderedStats[i - 1])
                    ? standings[i - 1].Rank
                    : i + 1;

            var tpId = current.TournamentPlayer.Id;
            var isQualified = !hasOpen
                ? qualifiedIds.Contains(tpId)
                : current.TournamentPlayer.IsQualifiedForKnockout;

            standings.Add(new EvaluatedGroupPlayer(
                Rank: rank,
                TournamentPlayer: current.TournamentPlayer,
                MatchesPlayed: current.MatchesPlayed,
                OpenMatches: current.OpenMatches,
                Wins: current.Wins,
                Losses: current.Losses,
                WinRate: current.WinRate,
                LegsWon: current.LegsWon,
                LegsLost: current.LegsLost,
                LegDifference: current.LegDifference,
                IsQualifiedForKnockout: isQualified,
                IsTiedAtCutoff: !hasOpen && tiedIds.Contains(tpId),
                ResolvedViaTiebreaker: !hasOpen && qualifiedIds.Contains(tpId)));
        }

        return new GroupEvaluationResult(
            Group: tbGroup,
            EffectiveQualifiersPerGroup: effectiveQualifiers,
            IsTiebreaker: true,
            TotalRegularMatches: totalMatches,
            CompletedRegularMatches: completedMatches,
            OpenRegularMatches: openMatches,
            HasOpenRegularMatches: hasOpen,
            HasPendingTiebreaker: hasOpen,
            NeedsNewTiebreaker: false,
            TiebreakerRequired: false,
            TiebreakerStatusLabel: hasOpen ? "Tiebreaker läuft" : "Tiebreaker entschieden",
            RemainingSlotsForNewTiebreaker: 0,
            PlayersForNewTiebreaker: Array.Empty<TournamentPlayer>(),
            LinkedTiebreakerGroups: Array.Empty<Group>(),
            Standings: standings,
            QualifiedPlayersForKnockout: orderedStats
                .Where(s => qualifiedIds.Contains(s.TournamentPlayer.Id))
                .Select(s => s.TournamentPlayer)
                .ToList());
    }

    private static ILookup<int, Match> BuildMatchesLookup(
        IEnumerable<Group> groups,
        IEnumerable<Match>? allGroupMatches)
    {
        if (allGroupMatches is not null)
        {
            return allGroupMatches
                .Where(m => m.GroupId.HasValue)
                .ToLookup(m => m.GroupId!.Value);
        }

        return groups
            .SelectMany(g => g.Matches.Select(m => (GroupId: g.Id, Match: m)))
            .ToLookup(x => x.GroupId, x => x.Match);
    }

    private static List<TournamentPlayer> CollectGroupPlayers(
        Group group,
        IEnumerable<Match> groupMatches)
    {
        var byId = new Dictionary<int, TournamentPlayer>();

        foreach (var tp in group.TournamentPlayers)
        {
            byId.TryAdd(tp.Id, tp);
        }

        foreach (var participant in groupMatches.SelectMany(m => m.Participants))
        {
            if (participant.TournamentPlayer is not null)
            {
                byId.TryAdd(participant.TournamentPlayerId, participant.TournamentPlayer);
            }
        }

        return byId.Values.ToList();
    }

    private static List<PlayerScoreAccumulator> ComputePlayerStats(
        IEnumerable<TournamentPlayer> players,
        IEnumerable<Match> matches)
    {
        var accumulators = players.ToDictionary(
            tp => tp.Id,
            tp => new PlayerScoreAccumulator(tp));

        foreach (var match in matches)
        {
            if (match.Status == MatchStatus.Cancelled || IsByeMatch(match))
            {
                continue;
            }

            if (match.Status != MatchStatus.Completed)
            {
                foreach (var participant in match.Participants)
                {
                    if (accumulators.TryGetValue(participant.TournamentPlayerId, out var openAcc))
                    {
                        openAcc.OpenMatches++;
                    }
                }

                continue;
            }

            var hasWinner = match.Participants.Any(p => p.IsWinner);
            foreach (var participant in match.Participants)
            {
                if (!accumulators.TryGetValue(participant.TournamentPlayerId, out var acc))
                {
                    continue;
                }

                acc.MatchesPlayed++;
                if (hasWinner)
                {
                    if (participant.IsWinner)
                    {
                        acc.Wins++;
                    }
                    else
                    {
                        acc.Losses++;
                    }
                }

                var opponentScore = match.Participants
                    .Where(other =>
                        !ReferenceEquals(other, participant) &&
                        other.TournamentPlayerId != participant.TournamentPlayerId)
                    .Sum(other => other.Score);

                acc.LegsWon += participant.Score;
                acc.LegsLost += opponentScore;
            }
        }

        return accumulators.Values.ToList();
    }

    private static bool IsByeMatch(Match match) =>
        match.Status == MatchStatus.Completed && match.Participants.Count == 1;

    private static bool IsStrictlyBetter(PlayerScoreAccumulator a, PlayerScoreAccumulator b)
    {
        if (a.Wins != b.Wins) return a.Wins > b.Wins;
        if (a.LegDifference != b.LegDifference) return a.LegDifference > b.LegDifference;
        return a.LegsWon > b.LegsWon;
    }

    private static bool IsEqualScore(PlayerScoreAccumulator a, PlayerScoreAccumulator b) =>
        a.Wins == b.Wins && a.LegDifference == b.LegDifference && a.LegsWon == b.LegsWon;

    private static int CompareTiebreakerScores(
        List<TiebreakerRoundScore>? aRounds,
        List<TiebreakerRoundScore>? bRounds)
    {
        if ((aRounds is null || aRounds.Count == 0) && (bRounds is null || bRounds.Count == 0))
        {
            return 0;
        }

        if (aRounds is null || aRounds.Count == 0) return 1;
        if (bRounds is null || bRounds.Count == 0) return -1;

        var maxCount = Math.Max(aRounds.Count, bRounds.Count);
        for (var i = 0; i < maxCount; i++)
        {
            var aHas = i < aRounds.Count;
            var bHas = i < bRounds.Count;

            if (aHas && !bHas) return -1;
            if (!aHas && bHas) return 1;

            var aScore = aRounds[i];
            var bScore = bRounds[i];

            // Descending comparison: higher wins / legDiff / legsWon comes first (-1)
            var winsCmp = bScore.Wins.CompareTo(aScore.Wins);
            if (winsCmp != 0) return winsCmp;

            var diffCmp = bScore.LegDifference.CompareTo(aScore.LegDifference);
            if (diffCmp != 0) return diffCmp;

            var legsCmp = bScore.LegsWon.CompareTo(aScore.LegsWon);
            if (legsCmp != 0) return legsCmp;
        }

        return 0;
    }

    private static string FormatPlayerName(Player? player, int playerId)
    {
        if (player is null)
        {
            return $"Spieler #{playerId}";
        }

        var parts = new List<string>(3);
        if (!string.IsNullOrWhiteSpace(player.FirstName))
        {
            parts.Add(player.FirstName.Trim());
        }

        if (!string.IsNullOrWhiteSpace(player.Nickname))
        {
            parts.Add($"'{player.Nickname.Trim()}'");
        }

        if (!string.IsNullOrWhiteSpace(player.LastName))
        {
            parts.Add(player.LastName.Trim());
        }

        return parts.Count > 0 ? string.Join(" ", parts) : $"Spieler #{playerId}";
    }

    private sealed record TiebreakerRoundScore(
        int RoundIndex,
        int Wins,
        int LegDifference,
        int LegsWon);

    private sealed class PlayerScoreAccumulator
    {
        public PlayerScoreAccumulator(TournamentPlayer tournamentPlayer)
        {
            TournamentPlayer = tournamentPlayer;
        }

        public TournamentPlayer TournamentPlayer { get; }
        public int MatchesPlayed { get; set; }
        public int OpenMatches { get; set; }
        public int Wins { get; set; }
        public int Losses { get; set; }
        public int LegsWon { get; set; }
        public int LegsLost { get; set; }
        public int LegDifference => LegsWon - LegsLost;
        public double WinRate => MatchesPlayed > 0
            ? Math.Round((double)Wins / MatchesPlayed * 100, 1)
            : 0.0;
    }
}
