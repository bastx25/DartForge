using DartForge.Api.Infrastructure;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Matches;
using DartForge.EF.Models;
using DartForge.Shared.Enums;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace DartForge.Api.Services;

public class MatchService : IMatchService
{
    private readonly IUnitOfWork _uow;
    private readonly IMatchMakerService _matchMakerService;
    private readonly ITournamentAuthorizationService _authService;
    private readonly IMapper _mapper;

    public MatchService(
        IUnitOfWork uow,
        IMatchMakerService matchMakerService,
        ITournamentAuthorizationService authService,
        IMapper mapper)
    {
        _uow = uow;
        _matchMakerService = matchMakerService;
        _authService = authService;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<MatchDto>?> GetByBracketIdAsync(int bracketId, string ownerId, CancellationToken cancellationToken = default)
    {
        if (!await _authService.HasBracketAccessAsync(bracketId, ownerId))
        {
            return null;
        }

        var matches = await _uow.Repository<Match>().GetAllAsync(
            include: q => q
                .Include(m => m.Board)
                .Include(m => m.Participants)
                    .ThenInclude(p => p.TournamentPlayer)
                        .ThenInclude(tp => tp.Player),
            predicate: m => m.BracketId == bracketId,
            splitQuery: true,
            cancellationToken: cancellationToken);

        return matches.AdaptTraced<List<MatchDto>>(_mapper);
    }

    public async Task<MatchDto?> GetByIdAsync(int id, string ownerId, CancellationToken cancellationToken = default)
    {
        if (!await _authService.HasMatchAccessAsync(id, ownerId))
        {
            return null;
        }

        var match = await _uow.Repository<Match>().GetByKeyAsync(
            include: q => q
                .Include(m => m.Board)
                .Include(m => m.Participants)
                    .ThenInclude(p => p.TournamentPlayer)
                        .ThenInclude(tp => tp.Player),
            asNoTracking: true,
            splitQuery: true,
            cancellationToken: cancellationToken,
            id);

        return match?.AdaptTraced<MatchDto>(_mapper);
    }

    public async Task<MatchDto> CreateAsync(CreateMatchDto dto, string ownerId, CancellationToken cancellationToken = default)
    {
        if (dto.BoardId.HasValue && !await _authService.HasBoardAccessAsync(dto.BoardId.Value, ownerId))
        {
            throw new InvalidOperationException("Das ausgewählte Board existiert nicht oder gehört nicht zu deinem Benutzerkonto.");
        }

        if (dto.BracketId.HasValue && !await _authService.HasBracketAccessAsync(dto.BracketId.Value, ownerId))
        {
            throw new InvalidOperationException("Das ausgewählte Bracket existiert nicht oder gehört nicht zu deinem Benutzerkonto.");
        }

        if (dto.GroupId.HasValue && !await _authService.HasGroupAccessAsync(dto.GroupId.Value, ownerId))
        {
            throw new InvalidOperationException("Die ausgewählte Gruppe existiert nicht oder gehört nicht zu deinem Benutzerkonto.");
        }

        var entity = dto.AdaptTraced<Match>(_mapper);
        var createdMatch = await _uow.Repository<Match>().AddAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return createdMatch.AdaptTraced<MatchDto>(_mapper);
    }

    public async Task<bool> UpdateAsync(int id, UpdateMatchDto dto, string ownerId, CancellationToken cancellationToken = default)
    {
        if (!await _authService.HasMatchAccessAsync(id, ownerId))
        {
            return false;
        }

        if (dto.BoardId.HasValue && !await _authService.HasBoardAccessAsync(dto.BoardId.Value, ownerId))
        {
            throw new InvalidOperationException("Das ausgewählte Board existiert nicht oder gehört nicht zu deinem Benutzerkonto.");
        }

        MatchStatus? updatedStatus = null;
        var updated = await _uow.Repository<Match>().UpdateAsync(entity =>
        {
            dto.AdaptTraced(entity, _mapper);
            updatedStatus = entity.Status;
        }, cancellationToken, id);

        if (!updated)
        {
            return false;
        }

        await _uow.SaveChangesAsync(cancellationToken);

        if (updatedStatus == MatchStatus.Completed)
        {
            await _matchMakerService.AdvanceKnockoutAsync(id);
        }

        return true;
    }

    public async Task<bool> DeleteAsync(int id, string ownerId, CancellationToken cancellationToken = default)
    {
        if (!await _authService.HasMatchAccessAsync(id, ownerId))
        {
            return false;
        }

        var deleted = await _uow.Repository<Match>().DeleteAsync(cancellationToken, id);
        if (!deleted)
        {
            return false;
        }

        await _uow.SaveChangesAsync(cancellationToken);
        return true;
    }
}
