using DartForge.Api.Infrastructure;
using DartForge.Api.Interfaces;
using DartForge.Contracts.MatchParticipants;
using DartForge.EF.Models;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace DartForge.Api.Services;

public class MatchParticipantService : IMatchParticipantService
{
    private readonly IUnitOfWork _uow;
    private readonly IMatchMakerService _matchMakerService;
    private readonly ITournamentAuthorizationService _authService;
    private readonly IMapper _mapper;

    public MatchParticipantService(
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

    public async Task<IReadOnlyList<MatchParticipantDto>?> GetByMatchIdAsync(int matchId, string ownerId, CancellationToken cancellationToken = default)
    {
        if (!await _authService.HasMatchAccessAsync(matchId, ownerId))
        {
            return null;
        }

        var participants = await _uow.Repository<MatchParticipant>().GetAllAsync(
            include: q => q
                .Include(p => p.TournamentPlayer)
                    .ThenInclude(tp => tp.Player),
            predicate: p => p.MatchId == matchId,
            cancellationToken: cancellationToken);

        return participants.AdaptTraced<List<MatchParticipantDto>>(_mapper);
    }

    public async Task<(bool Found, bool HasAccess, MatchParticipantDto? Participant)> GetByIdAsync(int id, string ownerId, CancellationToken cancellationToken = default)
    {
        var participant = await _uow.Repository<MatchParticipant>().GetByKeyAsync(
            include: q => q
                .Include(p => p.TournamentPlayer)
                    .ThenInclude(tp => tp.Player),
            asNoTracking: true,
            splitQuery: false,
            cancellationToken: cancellationToken,
            id);

        if (participant is null)
        {
            return (false, false, null);
        }

        if (!await _authService.HasMatchAccessAsync(participant.MatchId, ownerId))
        {
            return (true, false, null);
        }

        return (true, true, participant.AdaptTraced<MatchParticipantDto>(_mapper));
    }

    public async Task<MatchParticipantDto?> CreateAsync(CreateMatchParticipantDto dto, string ownerId, CancellationToken cancellationToken = default)
    {
        if (!await _authService.HasMatchAccessAsync(dto.MatchId, ownerId))
        {
            return null;
        }

        var entity = dto.AdaptTraced<MatchParticipant>(_mapper);
        var created = await _uow.Repository<MatchParticipant>().AddAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return created.AdaptTraced<MatchParticipantDto>(_mapper);
    }

    public async Task<(bool Found, bool HasAccess)> UpdateAsync(int id, UpdateMatchParticipantDto dto, string ownerId, CancellationToken cancellationToken = default)
    {
        var existing = await _uow.Repository<MatchParticipant>().GetByKeyAsync(cancellationToken, id);
        if (existing is null)
        {
            return (false, false);
        }

        if (!await _authService.HasMatchAccessAsync(existing.MatchId, ownerId))
        {
            return (true, false);
        }

        await _uow.Repository<MatchParticipant>().UpdateAsync(
            entity => dto.AdaptTraced(entity, _mapper),
            cancellationToken,
            id);

        await _uow.SaveChangesAsync(cancellationToken);
        await _matchMakerService.AdvanceKnockoutAsync(existing.MatchId);

        return (true, true);
    }

    public async Task<(bool Found, bool HasAccess)> DeleteAsync(int id, string ownerId, CancellationToken cancellationToken = default)
    {
        var existing = await _uow.Repository<MatchParticipant>().GetByKeyAsync(cancellationToken, id);
        if (existing is null)
        {
            return (false, false);
        }

        if (!await _authService.HasMatchAccessAsync(existing.MatchId, ownerId))
        {
            return (true, false);
        }

        var deleted = await _uow.Repository<MatchParticipant>().DeleteAsync(cancellationToken, id);
        if (!deleted)
        {
            return (false, false);
        }

        await _uow.SaveChangesAsync(cancellationToken);
        return (true, true);
    }
}
