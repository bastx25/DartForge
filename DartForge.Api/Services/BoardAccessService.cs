using DartForge.Api.Infrastructure;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Boards;
using DartForge.Contracts.MatchParticipants;
using DartForge.EF.Models;
using DartForge.Shared.Enums;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace DartForge.Api.Services;

public class BoardAccessService : IBoardAccessService
{
    private readonly IUnitOfWork _uow;
    private readonly IMatchMakerService _matchMakerService;
    private readonly IMapper _mapper;

    public BoardAccessService(
        IUnitOfWork uow,
        IMatchMakerService matchMakerService,
        IMapper mapper)
    {
        _uow = uow;
        _matchMakerService = matchMakerService;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<PublicBoardDto>> GetAllPublicBoardsAsync(CancellationToken cancellationToken = default)
    {
        var boards = await _uow.Repository<Board>().GetAllAsync(
            include: q => q.Include(b => b.Location),
            sortBy: nameof(Board.Id),
            cancellationToken: cancellationToken);

        return boards.Select(b => new PublicBoardDto
        {
            Id = b.Id,
            Label = b.Label,
            LocationId = b.LocationId,
            LocationName = b.Location?.Name,
            IsActive = b.IsActive
        }).ToList();
    }

    public async Task<BoardDto?> GetBoardAsync(int boardId, CancellationToken cancellationToken = default)
    {
        var board = await _uow.Repository<Board>().GetByKeyAsync(
            include: q => q.Include(b => b.Location),
            asNoTracking: true,
            splitQuery: false,
            cancellationToken: cancellationToken,
            boardId);
        if (board is null || !board.IsActive)
        {
            return null;
        }

        return board.AdaptTraced<BoardDto>(_mapper);
    }

    public async Task<IReadOnlyList<BoardMatchDto>?> GetBoardMatchesAsync(int boardId, CancellationToken cancellationToken = default)
    {
        var board = await _uow.Repository<Board>().GetByKeyAsync(cancellationToken, boardId);
        if (board is null || !board.IsActive)
        {
            return null;
        }

        var matches = await _uow.Repository<Match>().GetAllAsync(
            include: q => q
                .Include(m => m.Bracket)
                    .ThenInclude(b => b!.Tournament)
                .Include(m => m.Group)
                    .ThenInclude(g => g!.Tournament)
                .Include(m => m.Participants)
                    .ThenInclude(p => p.TournamentPlayer)
                        .ThenInclude(tp => tp.Player),
            predicate: m => m.BoardId == boardId,
            splitQuery: true,
            cancellationToken: cancellationToken);

        return matches
            .OrderBy(m => m.PlannedStart)
            .ThenBy(m => m.Id)
            .Select(m => m.AdaptTraced<BoardMatchDto>(_mapper))
            .ToList();
    }

    public async Task<BoardMatchDto?> StartMatchAsync(int boardId, int matchId, CancellationToken cancellationToken = default)
    {
        var match = await _uow.Repository<Match>().GetByKeyAsync(
            include: q => q
                .Include(m => m.Bracket)
                    .ThenInclude(r => r!.Tournament)
                .Include(m => m.Group)
                    .ThenInclude(g => g!.Tournament)
                .Include(m => m.Participants)
                    .ThenInclude(p => p.TournamentPlayer)
                        .ThenInclude(tp => tp.Player),
            asNoTracking: false,
            splitQuery: true,
            cancellationToken: cancellationToken,
            matchId);

        if (match is null || match.BoardId != boardId)
        {
            return null;
        }

        if (match.Status == MatchStatus.Completed)
        {
            throw new InvalidOperationException("Das Spiel wurde bereits abgeschlossen.");
        }

        if (match.Status == MatchStatus.Cancelled)
        {
            throw new InvalidOperationException("Das Spiel wurde abgebrochen.");
        }

        if (match.Status == MatchStatus.InProgress)
        {
            return match.AdaptTraced<BoardMatchDto>(_mapper);
        }

        match.Status = MatchStatus.InProgress;
        match.ActualStart = DateTimeOffset.UtcNow;
        await _uow.SaveChangesAsync(cancellationToken);

        return match.AdaptTraced<BoardMatchDto>(_mapper);
    }

    public async Task<BoardMatchDto?> FinishMatchAsync(int boardId, int matchId, FinishBoardMatchDto dto, CancellationToken cancellationToken = default)
    {
        var match = await _uow.Repository<Match>().GetByKeyAsync(
            include: q => q
                .Include(m => m.Bracket)
                    .ThenInclude(r => r!.Tournament)
                .Include(m => m.Group)
                    .ThenInclude(g => g!.Tournament)
                .Include(m => m.Participants)
                    .ThenInclude(p => p.TournamentPlayer)
                        .ThenInclude(tp => tp.Player),
            asNoTracking: false,
            splitQuery: true,
            cancellationToken: cancellationToken,
            matchId);

        if (match is null || match.BoardId != boardId)
        {
            return null;
        }

        if (match.Status == MatchStatus.Completed)
        {
            throw new InvalidOperationException("Das Spiel wurde bereits abgeschlossen.");
        }

        if (match.Status == MatchStatus.Cancelled)
        {
            throw new InvalidOperationException("Das Spiel wurde abgebrochen.");
        }

        if (match.Participants.Count != 2)
        {
            throw new InvalidOperationException("Ein Spiel muss genau zwei Spieler haben.");
        }

        var submitted = dto.Participants
            .GroupBy(p => p.ParticipantId)
            .ToDictionary(g => g.Key, g => g.Last().Score);

        if (submitted.Count != match.Participants.Count ||
            match.Participants.Any(p => !submitted.ContainsKey(p.Id)))
        {
            throw new ArgumentException("Für beide Spieler muss ein Score übermittelt werden.");
        }

        var first = match.Participants.ElementAt(0);
        var second = match.Participants.ElementAt(1);
        var firstScore = submitted[first.Id];
        var secondScore = submitted[second.Id];

        if (firstScore == secondScore)
        {
            throw new ArgumentException("Ein Unentschieden ist hier nicht zulässig. Bitte einen eindeutigen Gewinner erfassen.");
        }

        first.Score = firstScore;
        second.Score = secondScore;
        first.IsWinner = firstScore > secondScore;
        second.IsWinner = secondScore > firstScore;

        match.Status = MatchStatus.Completed;
        match.ActualEnd = DateTimeOffset.UtcNow;
        match.ActualStart ??= match.ActualEnd;

        await _uow.SaveChangesAsync(cancellationToken);

        try
        {
            if (match.BracketId.HasValue)
            {
                await _matchMakerService.AdvanceKnockoutAsync(match.Id);
            }
            else if (match.GroupId.HasValue)
            {
                await _matchMakerService.RefreshGroupQualificationsAsync(match.GroupId.Value);
            }
        }
        catch
        {
        }

        return match.AdaptTraced<BoardMatchDto>(_mapper);
    }
}
