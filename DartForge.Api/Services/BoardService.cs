using DartForge.Api.Infrastructure;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Boards;
using DartForge.EF.Models;
using DartForge.Shared.Enums;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace DartForge.Api.Services
{
    public class BoardService : IBoardService
    {
        private readonly IUnitOfWork _uow;
        private readonly ITournamentAuthorizationService _authService;
        private readonly IMapper _mapper;

        public BoardService(
            IUnitOfWork uow,
            ITournamentAuthorizationService authService,
            IMapper mapper)
        {
            _uow = uow;
            _authService = authService;
            _mapper = mapper;
        }

        public async Task<IReadOnlyList<BoardDto>> GetAllByOwnerAsync(string ownerId, CancellationToken cancellationToken = default)
        {
            var boards = await _uow.Repository<Board>().GetAllAsync(
                include: q => q.Include(b => b.Location),
                predicate: b => b.OwnerId == ownerId,
                cancellationToken: cancellationToken);

            return boards.AdaptTraced<List<BoardDto>>(_mapper);
        }

        public async Task<IReadOnlyList<BoardDto>?> GetByLocationAsync(int locationId, string ownerId, CancellationToken cancellationToken = default)
        {
            var hasLocationAccess = await _authService.HasLocationAccessAsync(locationId, ownerId);
            if (!hasLocationAccess)
            {
                return null;
            }

            var boards = await _uow.Repository<Board>().GetAllAsync(
                include: q => q.Include(b => b.Location),
                predicate: b => b.LocationId == locationId && b.OwnerId == ownerId,
                cancellationToken: cancellationToken);

            return boards.AdaptTraced<List<BoardDto>>(_mapper);
        }

        public async Task<BoardDto?> GetByIdAsync(int id, string ownerId, CancellationToken cancellationToken = default)
        {
            var board = await _uow.Repository<Board>().GetByKeyAsync(
                include: q => q.Include(b => b.Location),
                asNoTracking: true,
                splitQuery: false,
                cancellationToken: cancellationToken,
                id);
            if (board is null || board.OwnerId != ownerId)
            {
                return null;
            }

            return board.AdaptTraced<BoardDto>(_mapper);
        }

        public async Task<BoardDto> CreateAsync(CreateBoardDto dto, string ownerId, CancellationToken cancellationToken = default)
        {
            var hasLocationAccess = await _authService.HasLocationAccessAsync(dto.LocationId, ownerId);
            if (!hasLocationAccess)
            {
                throw new InvalidOperationException("Der ausgewählte Austragungsort existiert nicht oder gehört nicht zu deinem Benutzerkonto.");
            }

            var entity = dto.AdaptTraced<Board>(_mapper);
            entity.OwnerId = ownerId;

            var created = await _uow.Repository<Board>().AddAsync(entity, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            var reloaded = await _uow.Repository<Board>().GetByKeyAsync(
                include: q => q.Include(b => b.Location),
                asNoTracking: true,
                splitQuery: false,
                cancellationToken: cancellationToken,
                created.Id);

            return (reloaded ?? created).AdaptTraced<BoardDto>(_mapper);
        }

        public async Task<BoardDto?> UpdateAsync(int id, UpdateBoardDto dto, string ownerId, CancellationToken cancellationToken = default)
        {
            var existing = await _uow.Repository<Board>().GetByKeyAsync(cancellationToken, id);
            if (existing is null || existing.OwnerId != ownerId)
            {
                return null;
            }

            var hasLocationAccess = await _authService.HasLocationAccessAsync(dto.LocationId, ownerId);
            if (!hasLocationAccess)
            {
                throw new InvalidOperationException("Der ausgewählte Austragungsort existiert nicht oder gehört nicht zu deinem Benutzerkonto.");
            }

            Board? updatedEntity = null;
            await _uow.Repository<Board>().UpdateAsync(entity =>
            {
                dto.AdaptTraced(entity, _mapper);
                updatedEntity = entity;
            }, cancellationToken, id);

            await _uow.SaveChangesAsync(cancellationToken);

            var reloaded = await _uow.Repository<Board>().GetByKeyAsync(
                include: q => q.Include(b => b.Location),
                asNoTracking: true,
                splitQuery: false,
                cancellationToken: cancellationToken,
                id);

            return (reloaded ?? updatedEntity!).AdaptTraced<BoardDto>(_mapper);
        }

        public async Task<bool> DeleteAsync(int id, string ownerId, CancellationToken cancellationToken = default)
        {
            var existing = await _uow.Repository<Board>().GetByKeyAsync(cancellationToken, id);
            if (existing is null || existing.OwnerId != ownerId)
            {
                return false;
            }

            var deleted = await _uow.Repository<Board>().DeleteAsync(cancellationToken, id);
            if (deleted)
            {
                await _uow.SaveChangesAsync(cancellationToken);
            }

            return deleted;
        }

        public async Task SetBoards(
            List<Group> groups,
            DateTimeOffset startTime,
            int matchDuration,
            int breakMinutes,
            string? userId = null)
        {
            var boards = await GetActiveBoards(userId);

            var matches = GetMatchesFromGroups(groups)
                .Where(m => m.Status != MatchStatus.Completed)
                .OrderBy(m => m.Id)
                .ToList();

            if (!boards.Any())
                throw new InvalidOperationException("Es sind noch keine aktiven Dartboards vorhanden. Bitte lege zuerst mindestens ein Dartboard an.");

            // Alle TournamentPlayer laden, die in den zu planenden Matches vorkommen.
            var tournamentPlayerIds = matches
                .SelectMany(m => m.Participants)
                .Select(mp => mp.TournamentPlayerId)
                .Distinct()
                .ToList();

            // Wichtig:
            // Availabilities explizit laden, weil die Collection beim Aufruf
            // möglicherweise noch nicht geladen wurde.
            var availabilities = await _uow.Repository<Availability>().GetAllAsync(
                predicate: a => tournamentPlayerIds.Contains(a.TournamentPlayerId));

            var playerAvailabilities = availabilities
                .GroupBy(a => a.TournamentPlayerId)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderBy(a => a.Start).ToList());

            // Slots, die durch bereits geplante Matches in dieser Planung
            // für einen TournamentPlayer belegt sind.
            var playerBusySlots =
                new Dictionary<int, List<(DateTimeOffset Start, DateTimeOffset End)>>();

            foreach (var playerId in tournamentPlayerIds)
            {
                playerBusySlots[playerId] =
                    new List<(DateTimeOffset Start, DateTimeOffset End)>();
            }

            // Wann ist welches Board wieder verfügbar?
            var boardAvailability = boards.ToDictionary(
                board => board.Id,
                board => startTime);

            foreach (var match in matches)
            {
                var participants = match.Participants
                    .ToList();

                if (participants.Count != 2)
                {
                    throw new InvalidOperationException(
                        $"Match {match.Id} hat nicht genau 2 MatchParticipants.");
                }

                var player1Id = participants[0].TournamentPlayerId;
                var player2Id = participants[1].TournamentPlayerId;

                var defaultAvailability = new List<Availability>
                {
                    new Availability
                    {
                        Start = startTime,
                        End = startTime.AddYears(10)
                    }
                };

                var p1Availabilities = playerAvailabilities.TryGetValue(player1Id, out var a1) && a1.Count > 0
                    ? a1
                    : defaultAvailability;

                var p2Availabilities = playerAvailabilities.TryGetValue(player2Id, out var a2) && a2.Count > 0
                    ? a2
                    : defaultAvailability;

                DateTimeOffset? selectedStart = null;
                DateTimeOffset? selectedEnd = null;
                Board? selectedBoard = null;

                // Boards nach frühester Verfügbarkeit durchsuchen.
                foreach (var board in boards
                    .OrderBy(b => boardAvailability[b.Id]))
                {
                    var earliestPossibleStart = boardAvailability[board.Id];

                    var playerSlot = FindEarliestCommonFreeSlot(
                        earliestPossibleStart,
                        matchDuration,
                        p1Availabilities,
                        p2Availabilities,
                        playerBusySlots[player1Id],
                        playerBusySlots[player2Id]);

                    if (playerSlot == null)
                        continue;

                    selectedStart = playerSlot.Value.Start;
                    selectedEnd = playerSlot.Value.End;
                    selectedBoard = board;

                    break;
                }

                if (selectedBoard == null ||
                    selectedStart == null ||
                    selectedEnd == null)
                {
                    throw new InvalidOperationException(
                        $"Für Match {match.Id} konnte kein gemeinsamer " +
                        $"verfügbarer Zeitraum für beide Spieler gefunden werden.");
                }

                // Match planen
                match.BoardId = selectedBoard.Id;
                match.PlannedStart = selectedStart;
                match.PlannedEnd = selectedEnd;

                // Board für nächstes Match blockieren
                boardAvailability[selectedBoard.Id] =
                    selectedEnd.Value.AddMinutes(breakMinutes);

                // Beide Spieler inklusive Pause für weitere Matches blockieren
                var endWithBreak = selectedEnd.Value.AddMinutes(breakMinutes);

                // Beide Spieler für diesen Zeitraum blockieren
                playerBusySlots[player1Id].Add(
                    (selectedStart.Value, endWithBreak));

                playerBusySlots[player2Id].Add(
                    (selectedStart.Value, endWithBreak));
            }
        }

        private static (DateTimeOffset Start, DateTimeOffset End)?
    FindEarliestCommonFreeSlot(
        DateTimeOffset earliestStart,
        int durationMinutes,
        List<Availability> player1Availabilities,
        List<Availability> player2Availabilities,
        List<(DateTimeOffset Start, DateTimeOffset End)> player1BusySlots,
        List<(DateTimeOffset Start, DateTimeOffset End)> player2BusySlots)
        {
            var duration = TimeSpan.FromMinutes(durationMinutes);

            foreach (var availability1 in player1Availabilities)
            {
                foreach (var availability2 in player2Availabilities)
                {
                    // Schnittmenge der beiden Availability-Fenster
                    var commonStart = Max(
                        availability1.Start,
                        availability2.Start,
                        earliestStart);

                    var commonEnd = Min(
                        availability1.End,
                        availability2.End);

                    if (commonStart + duration > commonEnd)
                        continue;

                    var candidateStart = commonStart;

                    while (candidateStart + duration <= commonEnd)
                    {
                        var candidateEnd = candidateStart + duration;

                        var player1Conflict = player1BusySlots.Any(
                            busy => Overlaps(
                                candidateStart,
                                candidateEnd,
                                busy.Start,
                                busy.End));

                        var player2Conflict = player2BusySlots.Any(
                            busy => Overlaps(
                                candidateStart,
                                candidateEnd,
                                busy.Start,
                                busy.End));

                        if (!player1Conflict && !player2Conflict)
                        {
                            return (candidateStart, candidateEnd);
                        }

                        // Wir müssen nach dem Ende der überschneidenden belegten Slots weitersuchen.
                        var nextBusyEnd = player1BusySlots
                            .Concat(player2BusySlots)
                            .Where(b => Overlaps(candidateStart, candidateEnd, b.Start, b.End))
                            .Select(b => b.End)
                            .DefaultIfEmpty(candidateStart.AddMinutes(1))
                            .Max();

                        candidateStart = Max(
                            candidateStart.AddMinutes(1),
                            nextBusyEnd);
                    }
                }
            }

            return null;
        }

        private static bool Overlaps(
    DateTimeOffset start1,
    DateTimeOffset end1,
    DateTimeOffset start2,
    DateTimeOffset end2)
        {
            return start1 < end2 && end1 > start2;
        }

        private static DateTimeOffset Max(
            params DateTimeOffset[] values)
        {
            return values.Max();
        }

        private static DateTimeOffset Min(
            params DateTimeOffset[] values)
        {
            return values.Min();
        }


        public async Task<List<Board>> GetActiveBoards(string? userId = null)
        {
            var boards = await _uow.Repository<Board>().GetAllAsync(
                predicate: string.IsNullOrWhiteSpace(userId)
                    ? b => b.IsActive
                    : b => b.IsActive && b.OwnerId == userId,
                sortBy: nameof(Board.Id));

            return boards.ToList();
        }

        public async Task SetBoards(
            List<Bracket> brackets,
            DateTimeOffset startTime,
            int matchDuration,
            int breakMinutes,
            string? userId = null)
        {
            var boards = await GetActiveBoards(userId);

            if (!boards.Any())
                throw new InvalidOperationException("Es sind noch keine aktiven Dartboards vorhanden. Bitte lege zuerst mindestens ein Dartboard an.");

            // Brackets nach Sequence sortieren, um die Runden chronologisch abzuarbeiten
            var orderedBrackets = brackets.OrderByDescending(b => b.Sequence).ToList();

            DateTimeOffset currentBracketStart = startTime;

            foreach (var bracket in orderedBrackets)
            {
                var matchesToSchedule = bracket.Matches
                    .Where(m => m.Status != MatchStatus.Completed)
                    .ToList();

                if (!matchesToSchedule.Any())
                    continue;

                // Startzeit der aktuellen Runde (Bracket) festlegen
                bracket.PlannedStart = currentBracketStart;

                // Jedes Bracket startet wieder bei Board 1.
                // Wir tracken die nächste freie Zeit pro Board für die aktuelle Runde.
                var boardAvailability = boards.ToDictionary(
                    board => board.Id,
                    board => currentBracketStart
                );

                DateTimeOffset maxMatchEndInBracket = currentBracketStart;

                foreach (var match in matchesToSchedule)
                {
                    // Board wählen, das am frühesten frei ist.
                    // Bei Zeitgleichheit wird nach Board.Id sortiert (Board 1 bevorzugt).
                    var selectedBoard = boards
                        .OrderBy(b => boardAvailability[b.Id])
                        .ThenBy(b => b.Id)
                        .First();

                    var matchStart = boardAvailability[selectedBoard.Id];
                    var matchEnd = matchStart.AddMinutes(matchDuration);

                    // Match Daten zuweisen
                    match.BoardId = selectedBoard.Id;
                    match.PlannedStart = matchStart;
                    match.PlannedEnd = matchEnd;

                    // Verfügbarkeit des Boards für das nächste Match in diesem Bracket aktualisieren (inkl. Pause)
                    boardAvailability[selectedBoard.Id] = matchEnd.AddMinutes(breakMinutes);

                    if (matchEnd > maxMatchEndInBracket)
                    {
                        maxMatchEndInBracket = matchEnd;
                    }
                }

                // Endzeit der aktuellen Runde ist das Ende des am längsten dauernden Matches
                bracket.PlannedEnd = maxMatchEndInBracket;

                // Die nächste Runde beginnt erst, wenn die vorherige Runde komplett abgeschlossen ist (zzgl. Pause)
                currentBracketStart = maxMatchEndInBracket.AddMinutes(breakMinutes);
            }
        }


        private List<Match> GetMatchesFromGroups(List<Group> groups)
        {
            var matches = new List<Match>();

            int maxMatches = groups.Max(g => g.Matches.Count);

            for (int i = 0; i < maxMatches; i++)
            {
                foreach (var group in groups)
                {
                    if (i < group.Matches.Count)
                    {
                        matches.Add(group.Matches.ElementAt(i));
                    }
                }
            }

            return matches;
        }
    }
}
