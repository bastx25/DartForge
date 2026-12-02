using DartForge.Api.Infrastructure;
using DartForge.Api.Interfaces;
using DartForge.Contracts.MatchMaker;
using DartForge.EF.Models;
using DartForge.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace DartForge.Api.Services
{
    public class MatchMakerService : IMatchMakerService
    {
        private readonly IUnitOfWork _uow;
        private readonly Random _random = Random.Shared;
        private readonly IBoardService _boardService;
        private readonly IGroupEvaluationService _groupEvaluationService;

        public MatchMakerService(
            IUnitOfWork uow,
            IBoardService boardService,
            IGroupEvaluationService groupEvaluationService)
        {
            _uow = uow;
            _boardService = boardService;
            _groupEvaluationService = groupEvaluationService;
        }

        public async Task GenerateGroupsAsync(int tournamentId, GenerateGroupsDto options)
        {
            ArgumentNullException.ThrowIfNull(options);

            var existingTournaments = await _uow.Repository<Tournament>().GetAllAsync(
                include: q => q
                    .Include(t => t.TournamentPlayers)
                    .Include(t => t.Configurations),
                predicate: t => t.Id == tournamentId,
                take: 1,
                asNoTracking: true);
            var existingTournament = existingTournaments.FirstOrDefault();

            #region Validation
            if (existingTournament == null)
                throw new KeyNotFoundException($"Turnier {tournamentId} wurde nicht gefunden.");

            ValidateGroupOptions(options);

            var playerIds = options.PlayerIds?.ToList();
            if (playerIds is not null)
            {
                if (playerIds.Count == 0)
                    throw new InvalidOperationException("Die Spielerliste darf nicht leer sein.");

                if (playerIds.Count != playerIds.Distinct().Count())
                    throw new InvalidOperationException("Ein Spieler darf in PlayerIds nicht mehrfach vorkommen.");

                var existingPlayerEntities = await _uow.Repository<Player>().GetAllAsync(
                    predicate: p => playerIds.Contains(p.Id));
                if (existingPlayerEntities.Count != playerIds.Count)
                {
                    var foundIds = existingPlayerEntities.Select(p => p.Id).ToHashSet();
                    var missing = playerIds.Where(id => !foundIds.Contains(id)).ToArray();
                    throw new KeyNotFoundException(
                        $"Folgende Spieler wurden nicht gefunden: {string.Join(", ", missing)}.");
                }
            }

            var selectedPlayerCount = playerIds?.Count ?? existingTournament.TournamentPlayers.Count;

            if (selectedPlayerCount == 0)
                throw new InvalidOperationException("Für das Turnier wurden keine Spieler gefunden.");

            if (options.GroupCount > selectedPlayerCount)
                throw new InvalidOperationException(
                    "Die Anzahl der Gruppen darf die Anzahl der ausgewählten Spieler nicht überschreiten.");

            if (options.QualifiersPerGroup > selectedPlayerCount / options.GroupCount)
            {
                throw new InvalidOperationException(
                    "Die Anzahl der Qualifikanten pro Gruppe ist größer als die maximal mögliche Gruppengröße.");
            }

            var existingConfig = existingTournament.Configurations
                .OrderByDescending(c => c.VersionNr)
                .FirstOrDefault();

            var startTime = options.StartTime ?? existingTournament.StartDate;
            var matchDuration = options.MatchDurationMinutes ?? existingConfig?.MatchDurationMinutes ?? 30;
            var breakMinutes = options.BreakBetweenMatchesMinutes ?? existingConfig?.BreakBetweenMatchesMinutes ?? 5;

            ValidateSchedule(startTime, matchDuration, breakMinutes);

            var activeBoards = await _boardService.GetActiveBoards(existingTournament.OwnerId);
            if (!activeBoards.Any())
                throw new InvalidOperationException("Es sind noch keine aktiven Dartboards vorhanden. Bitte lege zuerst mindestens ein Dartboard an.");
            #endregion Validation

            await DeleteAllTournamentGroupsAsync(tournamentId);
            await DeleteAllTournamentBracketsAsync(tournamentId);

            await SetTournamentPlayersAsync(tournamentId, options.PlayerIds);

            var tournaments = await _uow.Repository<Tournament>().GetAllAsync(
                include: q => q
                    .Include(t => t.TournamentPlayers)
                    .Include(t => t.Configurations),
                predicate: t => t.Id == tournamentId,
                take: 1,
                asNoTracking: false);
            var tournament = tournaments.First();

            var tournamentPlayers = playerIds is null
                ? tournament.TournamentPlayers.ToList()
                : tournament.TournamentPlayers
                    .Where(tp => playerIds.Contains(tp.PlayerId))
                    .ToList();

            // Shuffle first, then distribute round-robin. This gives groups whose sizes differ by at most one.
            var shuffledPlayers = tournamentPlayers.OrderBy(_ => _random.Next()).ToList();
            var groups = new List<Group>(options.GroupCount);

            // Generate Empty Groups
            for (var index = 0; index < options.GroupCount; index++)
            {
                groups.Add(new Group
                {
                    TournamentId = tournamentId,
                    Sequence = index + 1,
                    Name = CreateGroupName(index),
                    QualifiersPerGroup = options.QualifiersPerGroup
                });
            }

            // Distribute shuffled players into groups e.g. 5 Player 2 groups : Group A: 3 Players; GroupB : 2 Players
            for (var index = 0; index < shuffledPlayers.Count; index++)
            {
                var group = groups[index % groups.Count];
                group.TournamentPlayers.Add(shuffledPlayers[index]);
            }

            await ScheduleGroupMatches(groups);
            await _boardService.SetBoards(groups, startTime, matchDuration, breakMinutes, tournament.OwnerId);

            var latestConfig = tournament.Configurations
                .OrderByDescending(c => c.VersionNr)
                .FirstOrDefault();

            if (latestConfig != null)
            {
                latestConfig.GroupCount = groups.Count;
                latestConfig.PlayersPerGroup = options.PlayersPerGroup;
                latestConfig.QualifiersPerGroup = options.QualifiersPerGroup;
                latestConfig.MatchDurationMinutes = matchDuration;
                latestConfig.BreakBetweenMatchesMinutes = breakMinutes;
                latestConfig.KnockoutDrawMode = options.KnockoutDrawMode;
            }

            await _uow.Repository<Group>().AddRangeAsync(groups);
            await _uow.SaveChangesAsync();
        }

        public async Task SaveManualGroupsAsync(int tournamentId, ManualGroupSetupDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);

            if (dto.Groups == null || dto.Groups.Count == 0)
                throw new InvalidOperationException("Es muss mindestens eine Gruppe angegeben werden.");

            var allPlayerIds = dto.Groups.SelectMany(g => g.PlayerIds).ToList();

            if (allPlayerIds.Count == 0)
                throw new InvalidOperationException("Es wurden keine Spieler den Gruppen zugeordnet.");

            if (allPlayerIds.Count != allPlayerIds.Distinct().Count())
                throw new InvalidOperationException("Ein Spieler darf nur genau einer Gruppe zugeordnet sein.");

            foreach (var groupDto in dto.Groups)
            {
                if (string.IsNullOrWhiteSpace(groupDto.Name))
                    throw new InvalidOperationException("Jede Gruppe muss einen Namen haben.");

                if (groupDto.PlayerIds.Count < 2)
                    throw new InvalidOperationException($"Gruppe '{groupDto.Name}' muss mindestens 2 Spieler enthalten, um Spiele erstellen zu können.");
            }

            var groupNames = dto.Groups.Select(g => g.Name.Trim()).ToList();
            if (groupNames.Count != groupNames.Distinct(StringComparer.OrdinalIgnoreCase).Count())
                throw new InvalidOperationException("Die Gruppennamen müssen innerhalb des Turniers eindeutig sein.");

            var existingTournament = await _uow.Repository<Tournament>().GetByKeyAsync(
                include: q => q.Include(t => t.Configurations),
                asNoTracking: true,
                splitQuery: false,
                CancellationToken.None,
                tournamentId);

            if (existingTournament == null)
                throw new KeyNotFoundException($"Turnier {tournamentId} wurde nicht gefunden.");

            var preLatestConfig = existingTournament.Configurations
                .OrderByDescending(c => c.VersionNr)
                .FirstOrDefault();

            var preStartTime = dto.StartTime ?? existingTournament.StartDate;
            var preMatchDuration = dto.MatchDurationMinutes ?? preLatestConfig?.MatchDurationMinutes ?? 30;
            var preBreakMinutes = dto.BreakBetweenMatchesMinutes ?? preLatestConfig?.BreakBetweenMatchesMinutes ?? 5;

            ValidateSchedule(preStartTime, preMatchDuration, preBreakMinutes);

            var activeBoards = await _boardService.GetActiveBoards(existingTournament.OwnerId);
            if (!activeBoards.Any())
                throw new InvalidOperationException("Es sind noch keine aktiven Dartboards vorhanden. Bitte lege zuerst mindestens ein Dartboard an.");

            await DeleteAllTournamentGroupsAsync(tournamentId);
            await DeleteAllTournamentBracketsAsync(tournamentId);

            await SetTournamentPlayersAsync(tournamentId, allPlayerIds);

            var tournaments = await _uow.Repository<Tournament>().GetAllAsync(
                include: q => q
                    .Include(t => t.TournamentPlayers)
                    .Include(t => t.Configurations),
                predicate: t => t.Id == tournamentId,
                take: 1,
                asNoTracking: false);
            var tournament = tournaments.FirstOrDefault();

            if (tournament == null)
                throw new KeyNotFoundException($"Turnier {tournamentId} wurde nicht gefunden.");

            var tournamentPlayersMap = tournament.TournamentPlayers.ToDictionary(tp => tp.PlayerId, tp => tp);

            var groups = new List<Group>(dto.Groups.Count);

            for (var index = 0; index < dto.Groups.Count; index++)
            {
                var groupItem = dto.Groups[index];
                var group = new Group
                {
                    TournamentId = tournamentId,
                    Sequence = index + 1,
                    Name = groupItem.Name.Trim(),
                    QualifiersPerGroup = groupItem.QualifiersCount
                };

                foreach (var playerId in groupItem.PlayerIds)
                {
                    if (tournamentPlayersMap.TryGetValue(playerId, out var tp))
                    {
                        group.TournamentPlayers.Add(tp);
                    }
                }

                groups.Add(group);
            }

            var latestConfig = tournament.Configurations
                .OrderByDescending(c => c.VersionNr)
                .FirstOrDefault();

            var startTime = dto.StartTime ?? tournament.StartDate;
            var matchDuration = dto.MatchDurationMinutes ?? latestConfig?.MatchDurationMinutes ?? 30;
            var breakMinutes = dto.BreakBetweenMatchesMinutes ?? latestConfig?.BreakBetweenMatchesMinutes ?? 5;

            ValidateSchedule(startTime, matchDuration, breakMinutes);

            await ScheduleGroupMatches(groups);
            await _boardService.SetBoards(groups, startTime, matchDuration, breakMinutes, tournament.OwnerId);

            if (latestConfig != null)
            {
                latestConfig.GroupCount = groups.Count;
                latestConfig.QualifiersPerGroup = groups.Max(g => g.QualifiersPerGroup);
                latestConfig.MatchDurationMinutes = matchDuration;
                latestConfig.BreakBetweenMatchesMinutes = breakMinutes;
                latestConfig.KnockoutDrawMode = dto.KnockoutDrawMode;
            }

            await _uow.Repository<Group>().AddRangeAsync(groups);
            await _uow.SaveChangesAsync();
        }

        private async Task ScheduleGroupMatches(List<Group> groups)
        {
            var scheduledMatches = new List<MatchCandidate>();

            foreach (var group in groups)
            {
                var players = group.TournamentPlayers
                    .Select(gp => gp.Id)
                    .ToList();

                var candidates = CreateBracketRobinCandidates(group, players);
                scheduledMatches.AddRange(candidates);
            }

            var orderedMatches = OrderMatchesFairly(scheduledMatches);

            foreach (var candidate in orderedMatches)
            {
                var match = new Match
                {
                    Group = candidate.Group,
                    Status = candidate.IsBye ? MatchStatus.Completed : MatchStatus.Scheduled,
                    PlannedStart = null,
                    PlannedEnd = null,
                    ActualEnd = null,
                    BoardId = null,
                };

                foreach (var tournamentPlayerId in candidate.PlayerIds)
                {
                    match.Participants.Add(new MatchParticipant
                    {
                        TournamentPlayerId = tournamentPlayerId,
                        Score = 0,
                        IsWinner = candidate.IsBye
                    });
                }

                await _uow.Repository<Match>().AddAsync(match);
            }
        }


        public async Task GenerateKnockoutAsync(int tournamentId, GenerateGroupsDto options)
        {
            ArgumentNullException.ThrowIfNull(options);

            var outcome = await PrepareKnockoutQualificationAsync(tournamentId, options);
            if (outcome.HasPendingTiebreakers)
            {
                return;
            }

            if (outcome.QualifiedPlayers.Count < 2)
            {
                throw new InvalidOperationException(
                    "Nicht genügend qualifizierte Spieler für die K.-o.-Phase vorhanden (mindestens 2 erforderlich).");
            }

            await CreateKnockoutBrackets(
                tournamentId,
                options,
                outcome.QualifiedPlayers,
                outcome.GroupEvaluations);
        }

        private static bool IsPowerOf2(int count)
        {
            return count > 0 && (count & (count - 1)) == 0;
        }

        private async Task CreateKnockoutBrackets(
            int tournamentId,
            GenerateGroupsDto options,
            List<TournamentPlayer> qualifiedPlayers,
            IReadOnlyList<GroupEvaluationResult>? precomputedEvaluations = null)
        {
            await DeleteAllTournamentBracketsAsync(tournamentId);

            // Nächste Zweierpotenz berechnen (mindestens 2)
            int bracketSize = 2;
            while (bracketSize < qualifiedPlayers.Count)
            {
                bracketSize *= 2;
            }

            var brakets = CreateEmptyBrackets(tournamentId, bracketSize);

            // Spieler sortieren je nach gewähltem KnockoutDrawMode:
            List<TournamentPlayer> orderedPlayers;

            if (options.KnockoutDrawMode == KnockoutDrawMode.RankedSeeding)
            {
                IReadOnlyList<GroupEvaluationResult> evaluations;
                if (precomputedEvaluations is not null)
                {
                    evaluations = precomputedEvaluations;
                }
                else
                {
                    var groups = (await _uow.Repository<Group>().GetAllAsync(
                        include: q => q
                            .Include(g => g.SourceGroup)
                            .Include(g => g.TournamentPlayers)
                                .ThenInclude(tp => tp.Player),
                        predicate: g => g.TournamentId == tournamentId,
                        splitQuery: true,
                        asNoTracking: true)).ToList();

                    var groupMatches = (await _uow.Repository<Match>().GetAllAsync(
                        include: q => q
                            .Include(m => m.Participants)
                                .ThenInclude(p => p.TournamentPlayer)
                                    .ThenInclude(tp => tp.Player),
                        predicate: m => m.Group != null && m.Group.TournamentId == tournamentId,
                        splitQuery: true,
                        asNoTracking: true)).ToList();

                    evaluations = _groupEvaluationService.EvaluateTournamentGroups(
                        groups,
                        groupMatches,
                        options.QualifiersPerGroup);
                }

                var playerStatsMap = evaluations
                    .SelectMany(e => e.Standings)
                    .ToDictionary(s => s.TournamentPlayer.Id, s => s);

                // Gruppenübergreifende Rangliste:
                // 1. Gruppenrang (Gruppenerste vor Gruppenzweiten usw.)
                // 2. Siegquote (WinRate, fair bei unterschiedlicher Gruppengröße)
                // 3. Absolute Siege
                // 4. Leg-Differenz pro Match
                // 5. Absolute Leg-Differenz
                // 6. Gewonnene Legs
                // 7. Stabile Spieler-ID
                orderedPlayers = qualifiedPlayers
                    .Select(p => playerStatsMap.TryGetValue(p.Id, out var s)
                        ? s
                        : new EvaluatedGroupPlayer(0, p, 0, 0, 0, 0, 0, 0, 0, 0, true, false, false))
                    .OrderBy(s => s.Rank > 0 ? s.Rank : 999)
                    .ThenByDescending(s => s.WinRate)
                    .ThenByDescending(s => s.Wins)
                    .ThenByDescending(s => s.MatchesPlayed > 0 ? (double)s.LegDifference / s.MatchesPlayed : 0)
                    .ThenByDescending(s => s.LegDifference)
                    .ThenByDescending(s => s.LegsWon)
                    .ThenBy(s => s.TournamentPlayer.Id)
                    .Select(s => s.TournamentPlayer)
                    .ToList();
            }
            else
            {
                // Zufällige Auslosung (Random)
                orderedPlayers = qualifiedPlayers.OrderBy(_ => _random.Next()).ToList();
            }

            var pairings = GenerateBracketSeedPairings(bracketSize);
            var firstBracket = brakets[0];
            var firstRoundMatches = new List<Match>();
            var byeMatches = new List<Match>();

            for (int i = 0; i < pairings.Count; i++)
            {
                var (s1, s2) = pairings[i];
                var p1 = s1 <= orderedPlayers.Count ? orderedPlayers[s1 - 1] : null;
                var p2 = s2 <= orderedPlayers.Count ? orderedPlayers[s2 - 1] : null;

                if (p1 != null && p2 != null)
                {
                    firstRoundMatches.Add(new Match
                    {
                        BracketId = firstBracket.Id,
                        Bracket = firstBracket,
                        BoardId = null,
                        Status = MatchStatus.Scheduled,
                        Participants = new List<MatchParticipant>
                        {
                            new MatchParticipant
                            {
                                TournamentPlayerId = p1.Id,
                                TournamentPlayer = p1,
                                Score = 0,
                                IsWinner = false
                            },
                            new MatchParticipant
                            {
                                TournamentPlayerId = p2.Id,
                                TournamentPlayer = p2,
                                Score = 0,
                                IsWinner = false
                            }
                        }
                    });
                }
                else if (p1 != null || p2 != null)
                {
                    var byePlayer = p1 ?? p2!;
                    var byeMatch = new Match
                    {
                        BracketId = firstBracket.Id,
                        Bracket = firstBracket,
                        BoardId = null,
                        Status = MatchStatus.Completed,
                        Participants = new List<MatchParticipant>
                        {
                            new MatchParticipant
                            {
                                TournamentPlayerId = byePlayer.Id,
                                TournamentPlayer = byePlayer,
                                Score = 0,
                                IsWinner = true
                            }
                        }
                    };
                    firstRoundMatches.Add(byeMatch);
                    byeMatches.Add(byeMatch);
                }
            }
            firstBracket.Matches = firstRoundMatches;

            // Weitere K.-o.-Runden mit leeren Matches initialisieren
            for (int b = 1; b < brakets.Count; b++)
            {
                var braket = brakets[b];
                var matches = new List<Match>();
                for (int i = 0; i < braket.Sequence; i++)
                {
                    matches.Add(new Match
                    {
                        BracketId = braket.Id,
                        Bracket = braket,
                        BoardId = null,
                        Status = MatchStatus.Scheduled
                    });
                }
                braket.Matches = matches;
            }

            var tournament = await _uow.Repository<Tournament>().GetByKeyAsync(tournamentId);
            await _boardService.SetBoards(
                brakets,
                options.StartTime ?? DateTimeOffset.UtcNow,
                options.MatchDurationMinutes ?? 30,
                options.BreakBetweenMatchesMinutes ?? 5,
                tournament?.OwnerId);

            await _uow.Repository<Bracket>().AddRangeAsync(brakets);
            await _uow.SaveChangesAsync();

            // Freilose (Byes) automatisch in die nächste Runde vorrücken
            foreach (var byeMatch in byeMatches)
            {
                await AdvanceWinner(byeMatch);
            }
        }

        public static List<(int Seed1, int Seed2)> GenerateBracketSeedPairings(int bracketSize)
        {
            if (bracketSize < 2) return new List<(int, int)>();

            var round = new List<int> { 1, 2 };

            while (round.Count < bracketSize)
            {
                int nextSize = round.Count * 2;
                var nextRound = new List<int>(nextSize);
                for (int i = 0; i < round.Count; i++)
                {
                    nextRound.Add(round[i]);
                    nextRound.Add(nextSize + 1 - round[i]);
                }
                round = nextRound;
            }

            var pairings = new List<(int Seed1, int Seed2)>();
            for (int i = 0; i < round.Count; i += 2)
            {
                pairings.Add((round[i], round[i + 1]));
            }
            return pairings;
        }

        private List<Bracket> CreateEmptyBrackets(int tournamentId, int count)
        {
            var brakets = new List<Bracket>();

            for (int i = count; i >= 2; i /= 2)
            {
                brakets.Add(new Bracket
                {
                    TournamentId = tournamentId,
                    Sequence = i/2,
                    Name = GetKoGroupName(i)
                });
            }

            return brakets;
        }

        private string GetKoGroupName(int count)
        {
            return count switch
            {
                2 => "Finale",
                4 => "Halbfinale",
                8 => "Viertelfinale",
                _ => $"{count / 2}. Finale"
            };   
        }

        private async Task<KnockoutPreparationResult> PrepareKnockoutQualificationAsync(
            int tournamentId,
            GenerateGroupsDto options)
        {
            var tournaments = await _uow.Repository<Tournament>().GetAllAsync(
                include: q => q
                    .Include(t => t.TournamentPlayers)
                        .ThenInclude(tp => tp.Player)
                    .Include(t => t.Configurations),
                predicate: t => t.Id == tournamentId,
                take: 1,
                splitQuery: true,
                asNoTracking: false);
            var tournament = tournaments.FirstOrDefault();

            if (tournament == null)
                throw new KeyNotFoundException($"Turnier {tournamentId} wurde nicht gefunden.");

            ValidateGroupOptions(options);

            await DeleteAllTournamentBracketsAsync(tournamentId);

            var groups = (await _uow.Repository<Group>().GetAllAsync(
                include: q => q
                    .Include(g => g.SourceGroup)
                    .Include(g => g.TournamentPlayers)
                        .ThenInclude(tp => tp.Player),
                predicate: g => g.TournamentId == tournamentId,
                splitQuery: true,
                asNoTracking: false)).ToList();

            var groupMatches = (await _uow.Repository<Match>().GetAllAsync(
                include: q => q
                    .Include(m => m.Participants)
                        .ThenInclude(p => p.TournamentPlayer)
                            .ThenInclude(tp => tp.Player),
                predicate: m => m.Group != null && m.Group.TournamentId == tournamentId,
                splitQuery: true,
                asNoTracking: false)).ToList();

            var latestConfig = tournament.Configurations
                .OrderByDescending(c => c.VersionNr)
                .FirstOrDefault();

            var fallbackQualifiers = options.QualifiersPerGroup != 1
                ? options.QualifiersPerGroup
                : latestConfig?.QualifiersPerGroup is > 0
                    ? latestConfig.QualifiersPerGroup
                    : options.QualifiersPerGroup;

            var matchDuration = options.MatchDurationMinutes ?? latestConfig?.MatchDurationMinutes ?? 30;
            var breakMinutes = options.BreakBetweenMatchesMinutes ?? latestConfig?.BreakBetweenMatchesMinutes ?? 5;

            var hasAnyCompletedGroupMatch = groupMatches.Any(m =>
                !(m.Status == MatchStatus.Completed && m.Participants.Count == 1) &&
                m.Status == MatchStatus.Completed);

            var hasAnyTiebreakerGroup = groups.Any(g => _groupEvaluationService.IsTiebreakerGroup(g));

            // Respect manual qualification selections when no group matches have been completed yet.
            if (!hasAnyCompletedGroupMatch &&
                !hasAnyTiebreakerGroup &&
                tournament.TournamentPlayers.Any(tp => tp.IsQualifiedForKnockout))
            {
                var manualQualifiers = tournament.TournamentPlayers
                    .Where(tp => tp.IsQualifiedForKnockout)
                    .ToList();

                var fallbackStart = options.StartTime ??
                    groupMatches.Select(m => m.PlannedEnd).Max()?.AddMinutes(breakMinutes) ??
                    tournament.StartDate;
                options.StartTime = fallbackStart;

                return new KnockoutPreparationResult(
                    QualifiedPlayers: manualQualifiers,
                    HasPendingTiebreakers: false,
                    GroupEvaluations: _groupEvaluationService.EvaluateTournamentGroups(
                        groups,
                        groupMatches,
                        fallbackQualifiers));
            }

            var evaluations = _groupEvaluationService.EvaluateTournamentGroups(
                groups,
                groupMatches,
                fallbackQualifiers);

            var nextSequence = groups.Count > 0 ? groups.Max(g => g.Sequence) + 1 : 1;
            var newTiebreakerGroups = new List<Group>();

            foreach (var eval in evaluations)
            {
                if (!eval.NeedsNewTiebreaker ||
                    eval.PlayersForNewTiebreaker.Count < 2 ||
                    eval.RemainingSlotsForNewTiebreaker <= 0)
                {
                    continue;
                }

                var roundNumber = eval.LinkedTiebreakerGroups.Count + 1;
                var tbName = roundNumber == 1
                    ? $"Tiebreaker {eval.Group.Name}"
                    : $"Tiebreaker {eval.Group.Name} (Runde {roundNumber})";

                // Important: do NOT add TournamentPlayers to tbGroup.TournamentPlayers,
                // because EF would overwrite TournamentPlayer.GroupId away from the source group.
                var tbGroup = new Group
                {
                    TournamentId = tournamentId,
                    Sequence = nextSequence++,
                    Name = tbName,
                    QualifiersPerGroup = eval.RemainingSlotsForNewTiebreaker,
                    IsTiebreaker = true,
                    SourceGroupId = eval.Group.Id
                };

                var tbPlayerIds = eval.PlayersForNewTiebreaker.Select(tp => tp.Id).ToList();
                var candidates = CreateBracketRobinCandidates(tbGroup, tbPlayerIds);
                var orderedCandidates = OrderMatchesFairly(candidates);

                foreach (var candidate in orderedCandidates)
                {
                    var match = new Match
                    {
                        Group = tbGroup,
                        Status = MatchStatus.Scheduled,
                        PlannedStart = null,
                        PlannedEnd = null,
                        ActualEnd = null,
                        BoardId = null
                    };

                    foreach (var tournamentPlayerId in candidate.PlayerIds)
                    {
                        match.Participants.Add(new MatchParticipant
                        {
                            TournamentPlayerId = tournamentPlayerId,
                            Score = 0,
                            IsWinner = false
                        });
                    }

                    tbGroup.Matches.Add(match);
                }

                newTiebreakerGroups.Add(tbGroup);
            }

            var groupPhaseEnd = groupMatches.Select(m => m.PlannedEnd).Max();
            var startTime = options.StartTime ?? groupPhaseEnd?.AddMinutes(breakMinutes) ?? tournament.StartDate;

            if (newTiebreakerGroups.Count > 0)
            {
                await _boardService.SetBoards(
                    newTiebreakerGroups,
                    startTime,
                    matchDuration,
                    breakMinutes,
                    tournament.OwnerId);

                await _uow.Repository<Group>().AddRangeAsync(newTiebreakerGroups);
            }

            var qualifiedPlayerIds = evaluations
                .SelectMany(e => e.QualifiedPlayersForKnockout)
                .Select(tp => tp.Id)
                .ToHashSet();

            foreach (var player in tournament.TournamentPlayers)
            {
                player.IsQualifiedForKnockout = qualifiedPlayerIds.Contains(player.Id);
            }

            await _uow.SaveChangesAsync();

            var hasPendingTiebreakers =
                newTiebreakerGroups.Count > 0 ||
                evaluations.Any(e => e.HasPendingTiebreaker || e.NeedsNewTiebreaker);

            var allMatchesEnd = groupMatches
                .Concat(newTiebreakerGroups.SelectMany(g => g.Matches))
                .Select(m => m.PlannedEnd)
                .Max();

            options.StartTime = options.StartTime ??
                allMatchesEnd?.AddMinutes(breakMinutes) ??
                startTime;

            var qualifiedPlayers = tournament.TournamentPlayers
                .Where(tp => qualifiedPlayerIds.Contains(tp.Id))
                .ToList();

            return new KnockoutPreparationResult(
                QualifiedPlayers: qualifiedPlayers,
                HasPendingTiebreakers: hasPendingTiebreakers,
                GroupEvaluations: evaluations);
        }

        public async Task RefreshGroupQualificationsAsync(int groupId)
        {
            var targetGroups = await _uow.Repository<Group>().GetAllAsync(
                predicate: g => g.Id == groupId,
                take: 1,
                asNoTracking: true);

            var targetGroup = targetGroups.FirstOrDefault();
            if (targetGroup is null)
            {
                return;
            }

            var tournamentId = targetGroup.TournamentId;

            var tournaments = await _uow.Repository<Tournament>().GetAllAsync(
                include: q => q
                    .Include(t => t.TournamentPlayers)
                    .Include(t => t.Configurations),
                predicate: t => t.Id == tournamentId,
                take: 1,
                splitQuery: true,
                asNoTracking: false);

            var tournament = tournaments.FirstOrDefault();
            if (tournament is null)
            {
                return;
            }

            var groups = (await _uow.Repository<Group>().GetAllAsync(
                include: q => q
                    .Include(g => g.SourceGroup)
                    .Include(g => g.TournamentPlayers)
                        .ThenInclude(tp => tp.Player),
                predicate: g => g.TournamentId == tournamentId,
                splitQuery: true,
                asNoTracking: true)).ToList();

            var groupMatches = (await _uow.Repository<Match>().GetAllAsync(
                include: q => q
                    .Include(m => m.Participants)
                        .ThenInclude(p => p.TournamentPlayer)
                            .ThenInclude(tp => tp.Player),
                predicate: m => m.Group != null && m.Group.TournamentId == tournamentId,
                splitQuery: true,
                asNoTracking: true)).ToList();

            var fallbackQualifiers = tournament.Configurations
                .OrderByDescending(c => c.VersionNr)
                .Select(c => (int?)c.QualifiersPerGroup)
                .FirstOrDefault();

            var evaluations = _groupEvaluationService.EvaluateTournamentGroups(
                groups,
                groupMatches,
                fallbackQualifiers);

            var playersById = tournament.TournamentPlayers.ToDictionary(tp => tp.Id);

            foreach (var eval in evaluations)
            {
                if (eval.HasOpenRegularMatches || eval.TotalRegularMatches == 0)
                {
                    continue;
                }

                var qualifiedIds = eval.QualifiedPlayersForKnockout
                    .Select(tp => tp.Id)
                    .ToHashSet();

                foreach (var standing in eval.Standings)
                {
                    if (playersById.TryGetValue(standing.TournamentPlayer.Id, out var trackedTp))
                    {
                        trackedTp.IsQualifiedForKnockout = qualifiedIds.Contains(trackedTp.Id);
                    }
                }
            }

            await _uow.SaveChangesAsync();
        }

        public sealed record GroupWinner(int GroupId, MatchParticipant Player);

        private sealed record KnockoutPreparationResult(
            List<TournamentPlayer> QualifiedPlayers,
            bool HasPendingTiebreakers,
            IReadOnlyList<GroupEvaluationResult> GroupEvaluations);

        public async Task AdvanceKnockoutAsync(int matchId)
        {
            var match = await _uow.Repository<Match>().GetByKeyAsync(
                include: q => q
                    .Include(m => m.Bracket)
                        .ThenInclude(r => r!.Tournament)
                    .Include(m => m.Participants)
                        .ThenInclude(p => p.TournamentPlayer)
                            .ThenInclude(tp => tp.Player),
                asNoTracking: false,
                splitQuery: true,
                CancellationToken.None,
                matchId);

            if (match != null && match.Status == MatchStatus.Completed && match.Participants.Any(p => p.IsWinner))
            {
                if (match.BracketId.HasValue)
                {
                    await AdvanceWinner(match);
                }
                else if (match.GroupId.HasValue)
                {
                    await RefreshGroupQualificationsAsync(match.GroupId.Value);
                }
            }
        }

        private static void ValidateGroupOptions(GenerateGroupsDto options)
        {
            if (options.GroupCount is < 1 or > 64)
                throw new InvalidOperationException("Die Anzahl der Gruppen muss zwischen 1 und 64 liegen.");

            if (options.QualifiersPerGroup is < 1 or > 64)
                throw new InvalidOperationException("Die Anzahl der Qualifikanten pro Gruppe muss zwischen 1 und 64 liegen.");

            if (options.PlayersPerGroup is <= 0)
                throw new InvalidOperationException("PlayersPerGroup muss größer als 0 sein.");
        }

        private static void ValidateSchedule(DateTimeOffset startTime, int duration, int breakMinutes)
        {
            if (duration is < 1 or > 240)
                throw new InvalidOperationException("Die Matchdauer muss zwischen 1 und 240 Minuten liegen.");

            if (breakMinutes is < 0 or > 120)
                throw new InvalidOperationException("Die Pause muss zwischen 0 und 120 Minuten liegen.");

            if (startTime == default)
                throw new InvalidOperationException("StartTime ist ungültig.");
        }

        /// <summary>
        /// Creates an alphabetical group name based on a zero-based index.
        /// The naming follows a spreadsheet-like pattern: A, B, ..., Z, AA, AB, ...
        /// </summary>
        /// <param name="zeroBasedIndex">The zero-based index used to generate the group name.</param>
        /// <returns>An alphabetical group name corresponding to the specified index.</returns>
        private static string CreateGroupName(int zeroBasedIndex)
        {
            var value = zeroBasedIndex + 1;
            var result = string.Empty;

            while (value > 0)
            {
                value--;
                result = (char)('A' + (value % 26)) + result;
                value /= 26;
            }

            return "Gruppe " + result;
        }


        private static List<MatchCandidate> CreateBracketRobinCandidates(
    Group group,
    List<int> players)
        {
            var result = new List<MatchCandidate>();

            for (var i = 0; i < players.Count; i++)
            {
                for (var j = i + 1; j < players.Count; j++)
                {
                    result.Add(new MatchCandidate(
                        group,
                        new[] { players[i], players[j] },
                        false));
                }
            }

            return result;
        }

        private List<MatchCandidate> OrderMatchesFairly(List<MatchCandidate> candidates)
        {
            // Byes are completed administrative records and do not consume a scheduled
            // match slot. Keep them out of the fairness heuristic for playable matches.
            var playable = candidates.Where(c => !c.IsBye).ToList();
            var byes = candidates.Where(c => c.IsBye).OrderBy(_ => _random.Next()).ToList();

            var remaining = playable
                .OrderBy(_ => _random.Next())
                .ToList();
            var ordered = new List<MatchCandidate>(candidates.Count);
            var lastPosition = new Dictionary<int, int>();

            while (remaining.Count > 0)
            {
                var best = remaining
                    .Select(candidate => new
                    {
                        Candidate = candidate,
                        Consecutive = candidate.PlayerIds.Count(id =>
                            lastPosition.TryGetValue(id, out var position) && position == ordered.Count - 1),
                        MaxRecency = candidate.PlayerIds
                            .Select(id => lastPosition.TryGetValue(id, out var position)
                                ? ordered.Count - position
                                : int.MaxValue)
                            .DefaultIfEmpty(int.MaxValue)
                            .Min()
                    })
                    .OrderBy(x => x.Consecutive)
                    .ThenByDescending(x => x.MaxRecency)
                    .ThenBy(_ => _random.Next())
                    .First();

                ordered.Add(best.Candidate);
                remaining.Remove(best.Candidate);

                foreach (var playerId in best.Candidate.PlayerIds)
                    lastPosition[playerId] = ordered.Count - 1;
            }

            ordered.AddRange(byes);
            return ordered;
        }

        public async Task AdvanceWinner(Match match)
        {
            var braket = match.Bracket ?? await _uow.Repository<Bracket>().GetByKeyAsync(match.BracketId!);
            if (braket == null)
            {
                return;
            }

            var winner = match.Participants.FirstOrDefault(p => p.IsWinner);
            if (winner == null) return;

            var brakets = (await _uow.Repository<Bracket>().GetAllAsync(
                include: q => q
                    .Include(b => b.Matches)
                        .ThenInclude(m => m.Participants),
                predicate: b => b.TournamentId == braket.TournamentId,
                splitQuery: true,
                asNoTracking: false)).ToList();

            var curBracket = brakets.FirstOrDefault(b => b.Id == braket.Id);
            if (curBracket == null) return;

            var nextBracket = brakets.OrderByDescending(b => b.Sequence).FirstOrDefault(b => b.Sequence < curBracket.Sequence);
            if (nextBracket == null) return;

            var matchIndex = curBracket.Matches
                .OrderBy(m => m.Id)
                .ToList()
                .FindIndex(m => m.Id == match.Id);

            if (matchIndex < 0) return;

            var targetMatchIndex = matchIndex / 2;
            var orderedNextMatches = nextBracket.Matches.OrderBy(m => m.Id).ToList();
            if (targetMatchIndex >= orderedNextMatches.Count) return;

            var nextMatch = orderedNextMatches[targetMatchIndex];

            // Prevent adding duplicate winner
            if (nextMatch.Participants.Any(p => p.TournamentPlayerId == winner.TournamentPlayerId))
            {
                return;
            }

            if (nextMatch.Participants.Count < 2)
            {
                nextMatch.Participants.Add(new MatchParticipant
                {
                    Match = nextMatch,
                    MatchId = nextMatch.Id,
                    TournamentPlayer = winner.TournamentPlayer,
                    TournamentPlayerId = winner.TournamentPlayerId,
                    Score = 0,
                    IsWinner = false
                });

                await _uow.SaveChangesAsync();
            }
        }

        private async Task DeleteAllTournamentGroupsAsync(int tournamentId)
        {
            var tournamentPlayers = await _uow.Repository<TournamentPlayer>().GetAllAsync(
                predicate: tp => tp.TournamentId == tournamentId && tp.GroupId != null,
                asNoTracking: false);

            foreach (var tp in tournamentPlayers)
            {
                tp.GroupId = null;
                tp.Group = null;
            }

            var groupMatches = await _uow.Repository<Match>().GetAllAsync(
                predicate: m => m.Group != null && m.Group.TournamentId == tournamentId,
                asNoTracking: false);

            if (groupMatches.Count > 0)
            {
                _uow.Repository<Match>().RemoveRange(groupMatches);
            }

            var groups = await _uow.Repository<Group>().GetAllAsync(
                predicate: g => g.TournamentId == tournamentId,
                asNoTracking: false);

            var childTiebreakerGroups = groups
                .Where(g => g.SourceGroupId.HasValue || g.IsTiebreaker)
                .ToList();

            if (childTiebreakerGroups.Count > 0)
            {
                _uow.Repository<Group>().RemoveRange(childTiebreakerGroups);
                await _uow.SaveChangesAsync();
            }

            var remainingGroups = groups
                .Where(g => !g.SourceGroupId.HasValue && !g.IsTiebreaker)
                .ToList();

            if (remainingGroups.Count > 0)
            {
                _uow.Repository<Group>().RemoveRange(remainingGroups);
            }

            await _uow.SaveChangesAsync();
        }

        private async Task DeleteAllTournamentBracketsAsync(int tournamentId)
        {
            var bracketMatches = await _uow.Repository<Match>().GetAllAsync(
                predicate: m => m.Bracket != null && m.Bracket.TournamentId == tournamentId,
                asNoTracking: false);

            if (bracketMatches.Count > 0)
            {
                _uow.Repository<Match>().RemoveRange(bracketMatches);
            }

            var brackets = await _uow.Repository<Bracket>().GetAllAsync(
                predicate: b => b.TournamentId == tournamentId,
                asNoTracking: false);

            if (brackets.Count > 0)
            {
                _uow.Repository<Bracket>().RemoveRange(brackets);
            }

            await _uow.SaveChangesAsync();
        }

        private async Task SetTournamentPlayersAsync(int tournamentId, IEnumerable<int>? playerIds)
        {
            if (playerIds is null)
            {
                return;
            }

            var distinctIds = playerIds.Distinct().ToList();
            if (distinctIds.Count == 0)
            {
                return;
            }

            var existingPlayers = await _uow.Repository<TournamentPlayer>().GetAllAsync(
                predicate: tp => tp.TournamentId == tournamentId,
                asNoTracking: false);
            var existingPlayerIds = existingPlayers.Select(tp => tp.PlayerId).ToHashSet();

            var distinctSet = distinctIds.ToHashSet();
            var toRemove = existingPlayers
                .Where(tp => !distinctSet.Contains(tp.PlayerId))
                .ToList();

            if (toRemove.Count > 0)
            {
                _uow.Repository<TournamentPlayer>().RemoveRange(toRemove);
            }

            var newEntries = distinctIds
                .Where(id => !existingPlayerIds.Contains(id))
                .Select(id => new TournamentPlayer
                {
                    TournamentId = tournamentId,
                    PlayerId = id
                })
                .ToList();

            if (newEntries.Count > 0)
            {
                await _uow.Repository<TournamentPlayer>().AddRangeAsync(newEntries);
            }

            if (toRemove.Count > 0 || newEntries.Count > 0)
            {
                await _uow.SaveChangesAsync();
            }
        }

        private sealed record MatchCandidate(Group Group, IReadOnlyList<int> PlayerIds, bool IsBye);

    }
}
