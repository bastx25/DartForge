using DartForge.Api.Infrastructure;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Brackets;
using DartForge.Contracts.Matches;
using DartForge.EF.Models;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace DartForge.Api.Services;

public class BracketService : IBracketService
{
    private readonly IUnitOfWork _uow;
    private readonly ITournamentAuthorizationService _authService;
    private readonly IMapper _mapper;

    public BracketService(
        IUnitOfWork uow,
        ITournamentAuthorizationService authService,
        IMapper mapper)
    {
        _uow = uow;
        _authService = authService;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<BracketDto>?> GetByTournamentAsync(int tournamentId, string ownerId, CancellationToken cancellationToken = default)
    {
        if (!await _authService.HasTournamentAccessAsync(tournamentId, ownerId))
        {
            return null;
        }

        var brackets = await _uow.Repository<Bracket>().GetAllAsync(
            predicate: b => b.TournamentId == tournamentId,
            cancellationToken: cancellationToken);

        return brackets.AdaptTraced<List<BracketDto>>(_mapper);
    }

    public async Task<BracketDto?> GetByIdAsync(int id, string ownerId, CancellationToken cancellationToken = default)
    {
        if (!await _authService.HasBracketAccessAsync(id, ownerId))
        {
            return null;
        }

        var bracket = await _uow.Repository<Bracket>().GetByKeyAsync(cancellationToken, id);
        return bracket?.AdaptTraced<BracketDto>(_mapper);
    }

    public async Task<BracketDto?> CreateAsync(CreateBracketDto dto, string ownerId, CancellationToken cancellationToken = default)
    {
        if (!await _authService.HasTournamentAccessAsync(dto.TournamentId, ownerId))
        {
            return null;
        }

        var entity = dto.AdaptTraced<Bracket>(_mapper);
        var created = await _uow.Repository<Bracket>().AddAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return created.AdaptTraced<BracketDto>(_mapper);
    }

    public async Task<bool> UpdateAsync(int id, UpdateBracketDto dto, string ownerId, CancellationToken cancellationToken = default)
    {
        if (!await _authService.HasBracketAccessAsync(id, ownerId))
        {
            return false;
        }

        var updated = await _uow.Repository<Bracket>().UpdateAsync(
            entity => dto.AdaptTraced(entity, _mapper),
            cancellationToken,
            id);

        if (!updated)
        {
            return false;
        }

        await _uow.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, string ownerId, CancellationToken cancellationToken = default)
    {
        if (!await _authService.HasBracketAccessAsync(id, ownerId))
        {
            return false;
        }

        var matches = await _uow.Repository<Match>().GetAllAsync(
            predicate: m => m.BracketId == id,
            cancellationToken: cancellationToken,
            asNoTracking: false);

        if (matches.Count > 0)
        {
            _uow.Repository<Match>().RemoveRange(matches);
        }

        var deleted = await _uow.Repository<Bracket>().DeleteAsync(cancellationToken, id);
        if (!deleted)
        {
            return false;
        }

        await _uow.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<MatchDto>> GetMatchesByBracketIdAsync(int bracketId, CancellationToken cancellationToken = default)
    {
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
}
