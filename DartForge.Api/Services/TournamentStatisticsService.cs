using DartForge.Api.Infrastructure;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Statistics;
using DartForge.EF.Models;
using DartForge.Shared.Enums;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace DartForge.Api.Services;

public class TournamentStatisticsService : ITournamentStatisticsService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;

    public TournamentStatisticsService(IUnitOfWork uow, IMapper mapper)
    {
        _uow = uow;
        _mapper = mapper;
    }

    public async Task<TournamentStatisticsDto?> GetTournamentStatisticsAsync(
        int tournamentId,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return null;
        }

        var tournaments = await _uow.Repository<Tournament>().GetAllAsync(
            include: q => q
                .Include(t => t.Configurations)
                .Include(t => t.Groups)
                .Include(t => t.Brackets)
                .Include(t => t.TournamentPlayers)
                    .ThenInclude(tp => tp.Player)
                .Include(t => t.TournamentPlayers)
                    .ThenInclude(tp => tp.Group),
            predicate: t => t.Id == tournamentId && t.OwnerId == ownerId,
            take: 1,
            splitQuery: true,
            cancellationToken: cancellationToken,
            asNoTracking: true);

        var tournament = tournaments.FirstOrDefault();
        if (tournament is null)
        {
            return null;
        }

        var matches = await _uow.Repository<Match>().GetAllAsync(
            include: q => q
                .Include(m => m.Participants)
                    .ThenInclude(p => p.TournamentPlayer)
                        .ThenInclude(tp => tp.Player),
            predicate: m =>
                (m.Group != null && m.Group.TournamentId == tournamentId) ||
                (m.Bracket != null && m.Bracket.TournamentId == tournamentId),
            splitQuery: true,
            cancellationToken: cancellationToken,
            asNoTracking: true);

        var overview = tournament.AdaptTraced<StatisticsOverviewDto>(_mapper);
        var matchCounts = ComputeMatchCounts(matches);
        var groupMatchCounts = ComputeMatchCounts(matches.Where(m => m.GroupId.HasValue));
        var bracketMatchCounts = ComputeMatchCounts(matches.Where(m => m.BracketId.HasValue));

        overview.TotalMatches = matchCounts.TotalMatches;
        overview.CompletedMatches = matchCounts.CompletedMatches;
        overview.OpenMatches = matchCounts.OpenMatches;
        overview.NotStartedMatches = matchCounts.NotStartedMatches;
        overview.InProgressMatches = matchCounts.InProgressMatches;
        overview.CancelledMatches = matchCounts.CancelledMatches;
        overview.ByeMatches = matchCounts.ByeMatches;
        overview.MatchesWithoutBoard = matchCounts.MatchesWithoutBoard;
        overview.GroupMatchesTotal = groupMatchCounts.TotalMatches;
        overview.GroupMatchesCompleted = groupMatchCounts.CompletedMatches;
        overview.BracketMatchesTotal = bracketMatchCounts.TotalMatches;
        overview.BracketMatchesCompleted = bracketMatchCounts.CompletedMatches;
        overview.ProgressPercentage = matchCounts.ProgressPercentage;

        var players = ComputePlayerStatistics(tournament.TournamentPlayers, matches);

        var maxWins = players.Select(p => p.Wins).DefaultIfEmpty(0).Max();
        var mostWinsPlayers = maxWins > 0
            ? players.Where(p => p.Wins == maxWins).ToList()
            : new List<PlayerStatisticsDto>();

        var maxLosses = players.Select(p => p.Losses).DefaultIfEmpty(0).Max();
        var mostLossesPlayers = maxLosses > 0
            ? players.Where(p => p.Losses == maxLosses)
                .OrderByDescending(p => p.Losses)
                .ThenBy(p => p.WinRate)
                .ThenBy(p => p.PlayerName, StringComparer.OrdinalIgnoreCase)
                .ToList()
            : new List<PlayerStatisticsDto>();

        var completedRegularMatches = matches
            .Where(m => !IsByeMatch(m) && m.Status == MatchStatus.Completed)
            .ToList();

        var results = ComputeResultStatistics(completedRegularMatches);

        var groupOptions = tournament.Groups
            .OrderBy(g => g.Sequence)
            .ThenBy(g => g.Id)
            .ToList()
            .AdaptTraced<List<StatisticsGroupOptionDto>>(_mapper);

        var bracketOptions = tournament.Brackets
            .OrderByDescending(b => b.Sequence)
            .ThenBy(b => b.Id)
            .ToList()
            .AdaptTraced<List<StatisticsBracketOptionDto>>(_mapper);

        return new TournamentStatisticsDto
        {
            Overview = overview,
            MostWinsPlayers = mostWinsPlayers,
            MostLossesPlayers = mostLossesPlayers,
            Players = players,
            Results = results,
            Groups = groupOptions,
            Brackets = bracketOptions
        };
    }

    public async Task<GroupStatisticsDto?> GetGroupStatisticsAsync(
        int tournamentId,
        int groupId,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return null;
        }

        var groups = await _uow.Repository<Group>().GetAllAsync(
            include: q => q
                .Include(g => g.Tournament)
                .Include(g => g.TournamentPlayers)
                    .ThenInclude(tp => tp.Player),
            predicate: g =>
                g.Id == groupId &&
                g.TournamentId == tournamentId &&
                g.Tournament.OwnerId == ownerId,
            take: 1,
            splitQuery: true,
            cancellationToken: cancellationToken,
            asNoTracking: true);

        var group = groups.FirstOrDefault();
        if (group is null)
        {
            return null;
        }

        var matches = await _uow.Repository<Match>().GetAllAsync(
            include: q => q
                .Include(m => m.Participants)
                    .ThenInclude(p => p.TournamentPlayer)
                        .ThenInclude(tp => tp.Player),
            predicate: m => m.GroupId == groupId,
            splitQuery: true,
            cancellationToken: cancellationToken,
            asNoTracking: true);

        // Combine directly assigned group players with participants appearing in group matches,
        // because tiebreaker generation can reassign TournamentPlayer.GroupId.
        var playersById = group.TournamentPlayers.ToDictionary(tp => tp.Id);
        foreach (var participant in matches.SelectMany(m => m.Participants))
        {
            if (participant.TournamentPlayer is not null &&
                !playersById.ContainsKey(participant.TournamentPlayerId))
            {
                playersById[participant.TournamentPlayerId] = participant.TournamentPlayer;
            }
        }

        var standings = ComputeGroupStandings(playersById.Values, matches);

        var topPlayers = new List<GroupStandingRowDto>();
        if (standings.Any(s => s.MatchesPlayed > 0))
        {
            var leader = standings[0];
            topPlayers = standings
                .Where(s =>
                    s.Wins == leader.Wins &&
                    s.LegDifference == leader.LegDifference &&
                    s.LegsWon == leader.LegsWon)
                .ToList();
        }

        var qualifiedPlayers = standings
            .Where(s => s.IsQualifiedForKnockout)
            .ToList();

        var matchCounts = ComputeMatchCounts(matches);
        var completedRegularMatches = matches
            .Where(m => !IsByeMatch(m) && m.Status == MatchStatus.Completed)
            .ToList();

        var totalLegsPlayed = completedRegularMatches
            .SelectMany(m => m.Participants)
            .Sum(p => p.Score);

        var avgLegsPerMatch = completedRegularMatches.Count > 0
            ? Math.Round((double)totalLegsPlayed / completedRegularMatches.Count, 2)
            : 0.0;

        return new GroupStatisticsDto
        {
            GroupId = group.Id,
            TournamentId = group.TournamentId,
            TournamentName = group.Tournament.Name,
            GroupName = group.Name,
            Sequence = group.Sequence,
            QualifiersPerGroup = group.QualifiersPerGroup,
            IsTiebreaker = IsTiebreakerGroup(group),
            PlayerCount = standings.Count,
            TotalMatches = matchCounts.TotalMatches,
            CompletedMatches = matchCounts.CompletedMatches,
            OpenMatches = matchCounts.OpenMatches,
            NotStartedMatches = matchCounts.NotStartedMatches,
            InProgressMatches = matchCounts.InProgressMatches,
            CancelledMatches = matchCounts.CancelledMatches,
            ByeMatches = matchCounts.ByeMatches,
            MatchesWithoutBoard = matchCounts.MatchesWithoutBoard,
            ProgressPercentage = matchCounts.ProgressPercentage,
            TotalLegsPlayed = totalLegsPlayed,
            AverageLegsPerMatch = avgLegsPerMatch,
            Standings = standings,
            TopPlayers = topPlayers,
            QualifiedPlayers = qualifiedPlayers
        };
    }

    public async Task<BracketStatisticsDto?> GetBracketStatisticsAsync(
        int tournamentId,
        int bracketId,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return null;
        }

        var tournaments = await _uow.Repository<Tournament>().GetAllAsync(
            include: q => q.Include(t => t.Brackets),
            predicate: t => t.Id == tournamentId && t.OwnerId == ownerId,
            take: 1,
            cancellationToken: cancellationToken,
            asNoTracking: true);

        var tournament = tournaments.FirstOrDefault();
        var bracket = tournament?.Brackets.FirstOrDefault(b => b.Id == bracketId);
        if (tournament is null || bracket is null)
        {
            return null;
        }

        var nextBracket = tournament.Brackets
            .OrderByDescending(b => b.Sequence)
            .FirstOrDefault(b => b.Sequence < bracket.Sequence);

        var nextBracketId = nextBracket?.Id;

        var loadedMatches = await _uow.Repository<Match>().GetAllAsync(
            include: q => q
                .Include(m => m.Participants)
                    .ThenInclude(p => p.TournamentPlayer)
                        .ThenInclude(tp => tp.Player)
                .Include(m => m.Participants)
                    .ThenInclude(p => p.TournamentPlayer)
                        .ThenInclude(tp => tp.Group),
            predicate: m =>
                m.BracketId == bracketId ||
                (nextBracketId.HasValue && m.BracketId == nextBracketId.Value),
            splitQuery: true,
            cancellationToken: cancellationToken,
            asNoTracking: true);

        var matches = loadedMatches.Where(m => m.BracketId == bracketId).ToList();
        var nextBracketParticipantIds = nextBracketId.HasValue
            ? loadedMatches
                .Where(m => m.BracketId == nextBracketId.Value)
                .SelectMany(m => m.Participants)
                .Select(p => p.TournamentPlayerId)
                .ToHashSet()
            : new HashSet<int>();

        var matchCounts = ComputeMatchCounts(matches);
        var regularMatches = matches.Where(m => !IsByeMatch(m)).ToList();

        var waitingForOpponents = regularMatches.Count(m =>
            m.Status != MatchStatus.Completed &&
            m.Status != MatchStatus.Cancelled &&
            m.Participants.Count < 2);

        var readyToPlay = regularMatches.Count(m =>
            m.Status != MatchStatus.Completed &&
            m.Status != MatchStatus.Cancelled &&
            m.Participants.Count >= 2);

        var participantsByTpId = matches
            .SelectMany(m => m.Participants)
            .Where(p => p.TournamentPlayer is not null)
            .GroupBy(p => p.TournamentPlayerId)
            .Select(g => g.First().TournamentPlayer)
            .ToList();

        var players = ComputePlayerStatistics(participantsByTpId, matches);

        var assignedSlots = regularMatches.Sum(m => Math.Min(2, m.Participants.Count)) + matchCounts.ByeMatches;
        var expectedSlots = (regularMatches.Count * 2) + matchCounts.ByeMatches;
        var openParticipantSlots = Math.Max(0, expectedSlots - assignedSlots);

        var decidedEncounters = matchCounts.CompletedMatches + matchCounts.ByeMatches;
        var pendingEncounters = matchCounts.OpenMatches;

        var advancingWinnerIds = matches
            .Where(m => m.Status == MatchStatus.Completed)
            .SelectMany(m => m.Participants)
            .Where(p => p.IsWinner)
            .Select(p => p.TournamentPlayerId)
            .Distinct()
            .ToList();

        var advancedCount = nextBracket is not null
            ? advancingWinnerIds.Count(id => nextBracketParticipantIds.Contains(id))
            : 0;

        var isFinalBracket = nextBracket is null && matches.Count == 1;

        PlayerStatisticsDto? winner = null;
        if (isFinalBracket)
        {
            var finalMatch = matches.FirstOrDefault();
            if (finalMatch is not null && finalMatch.Status == MatchStatus.Completed)
            {
                var winnerParticipant = finalMatch.Participants.FirstOrDefault(p => p.IsWinner);
                if (winnerParticipant is not null)
                {
                    winner = players.FirstOrDefault(p =>
                        p.TournamentPlayerId == winnerParticipant.TournamentPlayerId);
                }
            }
        }

        var maxWins = players.Select(p => p.Wins).DefaultIfEmpty(0).Max();
        var topWinners = maxWins > 0
            ? players.Where(p => p.Wins == maxWins).ToList()
            : new List<PlayerStatisticsDto>();

        return new BracketStatisticsDto
        {
            BracketId = bracket.Id,
            TournamentId = bracket.TournamentId,
            TournamentName = tournament.Name,
            BracketName = FormatBracketName(bracket),
            Sequence = bracket.Sequence,
            Status = bracket.Status,
            PlannedStart = bracket.PlannedStart,
            PlannedEnd = bracket.PlannedEnd,
            ParticipantCount = players.Count,
            ExpectedSlots = expectedSlots,
            OpenParticipantSlots = openParticipantSlots,
            TotalMatches = matchCounts.TotalMatches,
            TotalEncounters = matches.Count,
            CompletedMatches = matchCounts.CompletedMatches,
            OpenMatches = matchCounts.OpenMatches,
            NotStartedMatches = matchCounts.NotStartedMatches,
            InProgressMatches = matchCounts.InProgressMatches,
            CancelledMatches = matchCounts.CancelledMatches,
            ByeMatches = matchCounts.ByeMatches,
            MatchesWithoutBoard = matchCounts.MatchesWithoutBoard,
            WaitingForOpponentsMatches = waitingForOpponents,
            ReadyToPlayMatches = readyToPlay,
            DecidedEncounters = decidedEncounters,
            PendingEncounters = pendingEncounters,
            ProgressPercentage = matchCounts.ProgressPercentage,
            IsFinalBracket = isFinalBracket,
            HasNextBracket = nextBracket is not null,
            NextBracketName = nextBracket is not null ? FormatBracketName(nextBracket) : null,
            AdvancingWinnersCount = advancingWinnerIds.Count,
            AdvancedToNextBracketCount = advancedCount,
            Winner = winner,
            TopWinners = topWinners,
            Players = players
        };
    }

    private static bool IsByeMatch(Match match) =>
        match.Status == MatchStatus.Completed && match.Participants.Count == 1;

    private static bool IsTiebreakerGroup(Group group) =>
        group.Name.Contains(MatchStatus.Tiebreaker.ToString(), StringComparison.OrdinalIgnoreCase);

    private static string FormatBracketName(Bracket bracket) =>
        !string.IsNullOrWhiteSpace(bracket.Name) ? bracket.Name : $"Runde {bracket.Sequence}";

    private static string FormatPlayerName(Player? player)
    {
        if (player is null)
        {
            return string.Empty;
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

        return string.Join(" ", parts);
    }

    private static MatchCountSummary ComputeMatchCounts(IEnumerable<Match> matches)
    {
        int totalRegular = 0;
        int completed = 0;
        int open = 0;
        int notStarted = 0;
        int inProgress = 0;
        int cancelled = 0;
        int byes = 0;
        int withoutBoard = 0;

        foreach (var match in matches)
        {
            if (IsByeMatch(match))
            {
                byes++;
                continue;
            }

            totalRegular++;

            if (match.Status != MatchStatus.Cancelled && match.BoardId is null)
            {
                withoutBoard++;
            }

            switch (match.Status)
            {
                case MatchStatus.Completed:
                    completed++;
                    break;
                case MatchStatus.Cancelled:
                    cancelled++;
                    break;
                case MatchStatus.Scheduled:
                    open++;
                    notStarted++;
                    break;
                case MatchStatus.InProgress:
                case MatchStatus.Tiebreaker:
                    open++;
                    inProgress++;
                    break;
            }
        }

        var playable = totalRegular - cancelled;
        var progress = playable > 0
            ? Math.Round((double)completed / playable * 100, 1)
            : byes > 0
                ? 100.0
                : 0.0;

        return new MatchCountSummary(
            totalRegular,
            completed,
            open,
            notStarted,
            inProgress,
            cancelled,
            byes,
            withoutBoard,
            progress);
    }

    private static Dictionary<int, PlayerAccumulator> AccumulatePlayerStats(
        IEnumerable<TournamentPlayer> players,
        IEnumerable<Match> matches)
    {
        var map = new Dictionary<int, PlayerAccumulator>();

        foreach (var tp in players)
        {
            map.TryAdd(tp.Id, new PlayerAccumulator(tp));
        }

        foreach (var match in matches)
        {
            if (match.Status == MatchStatus.Cancelled)
            {
                continue;
            }

            if (IsByeMatch(match))
            {
                var byeParticipant = match.Participants.First();
                var acc = GetOrAddAccumulator(map, byeParticipant);
                if (acc is not null && byeParticipant.IsWinner)
                {
                    acc.Byes++;
                }

                continue;
            }

            if (match.Status != MatchStatus.Completed)
            {
                foreach (var participant in match.Participants)
                {
                    var acc = GetOrAddAccumulator(map, participant);
                    if (acc is not null)
                    {
                        acc.OpenMatches++;
                    }
                }

                continue;
            }

            var hasWinner = match.Participants.Any(p => p.IsWinner);
            foreach (var participant in match.Participants)
            {
                var acc = GetOrAddAccumulator(map, participant);
                if (acc is null)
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
                    .Where(other => !ReferenceEquals(other, participant) &&
                                    other.TournamentPlayerId != participant.TournamentPlayerId)
                    .Sum(other => other.Score);

                acc.LegsWon += participant.Score;
                acc.LegsLost += opponentScore;
            }
        }

        return map;
    }

    private static PlayerAccumulator? GetOrAddAccumulator(
        Dictionary<int, PlayerAccumulator> map,
        MatchParticipant participant)
    {
        if (map.TryGetValue(participant.TournamentPlayerId, out var existing))
        {
            return existing;
        }

        if (participant.TournamentPlayer is null)
        {
            return null;
        }

        var created = new PlayerAccumulator(participant.TournamentPlayer);
        map[participant.TournamentPlayerId] = created;
        return created;
    }

    private static List<PlayerStatisticsDto> ComputePlayerStatistics(
        IEnumerable<TournamentPlayer> players,
        IEnumerable<Match> matches)
    {
        var accumulators = AccumulatePlayerStats(players, matches).Values;

        return accumulators
            .Select(acc =>
            {
                var tp = acc.TournamentPlayer;
                var name = FormatPlayerName(tp.Player);
                var legDiff = acc.LegsWon - acc.LegsLost;
                var winRate = acc.MatchesPlayed > 0
                    ? Math.Round((double)acc.Wins / acc.MatchesPlayed * 100, 1)
                    : 0.0;
                var avgLegs = acc.MatchesPlayed > 0
                    ? Math.Round((double)acc.LegsWon / acc.MatchesPlayed, 2)
                    : 0.0;

                return new PlayerStatisticsDto
                {
                    TournamentPlayerId = tp.Id,
                    PlayerId = tp.PlayerId,
                    PlayerName = string.IsNullOrWhiteSpace(name) ? $"Spieler #{tp.PlayerId}" : name,
                    Nickname = tp.Player?.Nickname,
                    GroupId = tp.GroupId,
                    GroupName = tp.Group?.Name,
                    IsQualifiedForKnockout = tp.IsQualifiedForKnockout,
                    MatchesPlayed = acc.MatchesPlayed,
                    OpenMatches = acc.OpenMatches,
                    Wins = acc.Wins,
                    Losses = acc.Losses,
                    Byes = acc.Byes,
                    WinRate = winRate,
                    LegsWon = acc.LegsWon,
                    LegsLost = acc.LegsLost,
                    LegDifference = legDiff,
                    AverageLegsWonPerMatch = avgLegs
                };
            })
            .OrderByDescending(p => p.Wins)
            .ThenByDescending(p => p.WinRate)
            .ThenByDescending(p => p.LegDifference)
            .ThenByDescending(p => p.LegsWon)
            .ThenBy(p => p.PlayerName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.TournamentPlayerId)
            .ToList();
    }

    private static List<GroupStandingRowDto> ComputeGroupStandings(
        IEnumerable<TournamentPlayer> players,
        IEnumerable<Match> matches)
    {
        var accumulators = AccumulatePlayerStats(players, matches).Values;

        // Follows the exact ranking criteria from MatchMakerService.GetGroupResults:
        // 1. Wins, 2. LegDifference, 3. LegsWon, 4. TournamentPlayerId
        var sorted = accumulators
            .Select(acc =>
            {
                var tp = acc.TournamentPlayer;
                var name = FormatPlayerName(tp.Player);
                var legDiff = acc.LegsWon - acc.LegsLost;
                var winRate = acc.MatchesPlayed > 0
                    ? Math.Round((double)acc.Wins / acc.MatchesPlayed * 100, 1)
                    : 0.0;

                return new GroupStandingRowDto
                {
                    TournamentPlayerId = tp.Id,
                    PlayerId = tp.PlayerId,
                    PlayerName = string.IsNullOrWhiteSpace(name) ? $"Spieler #{tp.PlayerId}" : name,
                    Nickname = tp.Player?.Nickname,
                    MatchesPlayed = acc.MatchesPlayed,
                    OpenMatches = acc.OpenMatches,
                    Wins = acc.Wins,
                    Losses = acc.Losses,
                    WinRate = winRate,
                    LegsWon = acc.LegsWon,
                    LegsLost = acc.LegsLost,
                    LegDifference = legDiff,
                    IsQualifiedForKnockout = tp.IsQualifiedForKnockout
                };
            })
            .OrderByDescending(r => r.Wins)
            .ThenByDescending(r => r.LegDifference)
            .ThenByDescending(r => r.LegsWon)
            .ThenBy(r => r.TournamentPlayerId)
            .ToList();

        for (var i = 0; i < sorted.Count; i++)
        {
            sorted[i].Rank = i + 1;
        }

        return sorted;
    }

    private static ResultStatisticsDto ComputeResultStatistics(IReadOnlyCollection<Match> completedRegularMatches)
    {
        if (completedRegularMatches.Count == 0)
        {
            return new ResultStatisticsDto();
        }

        int totalWins = 0;
        int totalLosses = 0;
        int totalLegsPlayed = 0;
        int cleanSweeps = 0;
        int closeMatches = 0;
        int? highestWinningScore = null;
        int? highestTotalLegs = null;
        var durations = new List<double>();
        var distributionCounts = new Dictionary<(int WinnerScore, int LoserScore), int>();
        int decisiveMatchesCount = 0;

        foreach (var match in completedRegularMatches)
        {
            var matchTotalLegs = match.Participants.Sum(p => p.Score);
            totalLegsPlayed += matchTotalLegs;

            if (!highestTotalLegs.HasValue || matchTotalLegs > highestTotalLegs.Value)
            {
                highestTotalLegs = matchTotalLegs;
            }

            if (match.ActualStart.HasValue &&
                match.ActualEnd.HasValue &&
                match.ActualEnd.Value > match.ActualStart.Value)
            {
                durations.Add((match.ActualEnd.Value - match.ActualStart.Value).TotalMinutes);
            }

            var hasWinner = match.Participants.Any(p => p.IsWinner);
            if (hasWinner)
            {
                totalWins += match.Participants.Count(p => p.IsWinner);
                totalLosses += match.Participants.Count(p => !p.IsWinner);
            }

            if (match.Participants.Count != 2 || !hasWinner)
            {
                continue;
            }

            var winner = match.Participants.FirstOrDefault(p => p.IsWinner);
            var loser = match.Participants.FirstOrDefault(p => !p.IsWinner);
            if (winner is null || loser is null)
            {
                continue;
            }

            decisiveMatchesCount++;

            if (!highestWinningScore.HasValue || winner.Score > highestWinningScore.Value)
            {
                highestWinningScore = winner.Score;
            }

            if (loser.Score == 0)
            {
                cleanSweeps++;
            }

            if (Math.Abs(winner.Score - loser.Score) == 1)
            {
                closeMatches++;
            }

            var key = (winner.Score, loser.Score);
            distributionCounts[key] = distributionCounts.GetValueOrDefault(key) + 1;
        }

        double? winLossRatio = totalLosses > 0
            ? Math.Round((double)totalWins / totalLosses, 2)
            : null;

        var distributions = distributionCounts
            .OrderByDescending(kvp => kvp.Value)
            .ThenByDescending(kvp => kvp.Key.WinnerScore)
            .ThenBy(kvp => kvp.Key.LoserScore)
            .Select(kvp => new ScoreDistributionDto
            {
                ScoreLabel = $"{kvp.Key.WinnerScore} : {kvp.Key.LoserScore}",
                WinnerScore = kvp.Key.WinnerScore,
                LoserScore = kvp.Key.LoserScore,
                Count = kvp.Value,
                Percentage = decisiveMatchesCount > 0
                    ? Math.Round((double)kvp.Value / decisiveMatchesCount * 100, 1)
                    : 0.0
            })
            .ToList();

        return new ResultStatisticsDto
        {
            CompletedMatches = completedRegularMatches.Count,
            TotalWins = totalWins,
            TotalLosses = totalLosses,
            WinLossRatio = winLossRatio,
            TotalLegsPlayed = totalLegsPlayed,
            AverageLegsPerMatch = Math.Round((double)totalLegsPlayed / completedRegularMatches.Count, 2),
            HighestWinningScore = highestWinningScore,
            HighestTotalLegsInMatch = highestTotalLegs,
            CleanSweeps = cleanSweeps,
            CloseMatches = closeMatches,
            AverageMatchDurationMinutes = durations.Count > 0 ? Math.Round(durations.Average(), 1) : null,
            ScoreDistributions = distributions
        };
    }

    private sealed record MatchCountSummary(
        int TotalMatches,
        int CompletedMatches,
        int OpenMatches,
        int NotStartedMatches,
        int InProgressMatches,
        int CancelledMatches,
        int ByeMatches,
        int MatchesWithoutBoard,
        double ProgressPercentage);

    private sealed class PlayerAccumulator
    {
        public PlayerAccumulator(TournamentPlayer tournamentPlayer)
        {
            TournamentPlayer = tournamentPlayer;
        }

        public TournamentPlayer TournamentPlayer { get; }
        public int MatchesPlayed { get; set; }
        public int OpenMatches { get; set; }
        public int Wins { get; set; }
        public int Losses { get; set; }
        public int Byes { get; set; }
        public int LegsWon { get; set; }
        public int LegsLost { get; set; }
    }
}
