using DartForge.Api.Infrastructure;
using DartForge.Api.Interfaces;
using DartForge.Contracts.TournamentPlayers;
using DartForge.EF.Models;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace DartForge.Api.Services;

public class TournamentPlayerService : ITournamentPlayerService
{
    private readonly IUnitOfWork _uow;
    private readonly ITournamentAuthorizationService _authService;
    private readonly IMapper _mapper;

    public TournamentPlayerService(
        IUnitOfWork uow,
        ITournamentAuthorizationService authService,
        IMapper mapper)
    {
        _uow = uow;
        _authService = authService;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<TournamentPlayerDto>?> GetByTournamentIdAsync(
        int tournamentId,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        if (!await _authService.HasTournamentAccessAsync(tournamentId, ownerId))
        {
            return null;
        }

        var players = await _uow.Repository<TournamentPlayer>().GetAllAsync(
            include: q => q
                .Include(tp => tp.Player)
                .Include(tp => tp.Group),
            predicate: tp => tp.TournamentId == tournamentId,
            sortBy: nameof(TournamentPlayer.Id),
            splitQuery: true,
            cancellationToken: cancellationToken);

        return players.AdaptTraced<List<TournamentPlayerDto>>(_mapper);
    }

    public async Task<TournamentPlayerDto?> AddPlayerToTournamentAsync(
        CreateTournamentPlayerDto dto,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        if (!await _authService.HasTournamentAccessAsync(dto.TournamentId, ownerId))
        {
            return null;
        }

        if (!await _authService.HasPlayerAccessAsync(dto.PlayerId, ownerId))
        {
            throw new InvalidOperationException("Der ausgewählte Spieler existiert nicht oder gehört nicht zu deinem Benutzerkonto.");
        }

        var existing = await _uow.Repository<TournamentPlayer>().AnyAsync(
            tp => tp.TournamentId == dto.TournamentId && tp.PlayerId == dto.PlayerId,
            cancellationToken);

        if (existing)
        {
            throw new InvalidOperationException("Dieser Spieler ist bereits diesem Turnier zugeordnet.");
        }

        if (dto.GroupId.HasValue)
        {
            var group = await _uow.Repository<Group>().GetByKeyAsync(cancellationToken, dto.GroupId.Value);
            if (group is null || group.TournamentId != dto.TournamentId)
            {
                throw new InvalidOperationException("Die ausgewählte Gruppe gehört nicht zu diesem Turnier.");
            }
        }

        var entity = dto.AdaptTraced<TournamentPlayer>(_mapper);
        var created = await _uow.Repository<TournamentPlayer>().AddAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        var loaded = await _uow.Repository<TournamentPlayer>().GetByKeyAsync(
            include: q => q
                .Include(tp => tp.Player)
                .Include(tp => tp.Group),
            asNoTracking: true,
            splitQuery: true,
            cancellationToken: cancellationToken,
            created.Id);

        return (loaded ?? created).AdaptTraced<TournamentPlayerDto>(_mapper);
    }

    public async Task<TournamentPlayerDto?> UpdateAsync(
        int id,
        UpdateTournamentPlayerDto dto,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        var existing = await _uow.Repository<TournamentPlayer>().GetByKeyAsync(
            include: q => q
                .Include(tp => tp.Tournament)
                .Include(tp => tp.Player)
                .Include(tp => tp.Group),
            asNoTracking: false,
            splitQuery: true,
            cancellationToken: cancellationToken,
            id);

        if (existing is null || existing.Tournament.OwnerId != ownerId)
        {
            return null;
        }

        if (dto.GroupId.HasValue)
        {
            var group = await _uow.Repository<Group>().GetByKeyAsync(cancellationToken, dto.GroupId.Value);
            if (group is null || group.TournamentId != existing.TournamentId)
            {
                throw new InvalidOperationException("Die ausgewählte Gruppe gehört nicht zu diesem Turnier.");
            }
        }

        existing.GroupId = dto.GroupId;
        existing.IsQualifiedForKnockout = dto.IsQualifiedForKnockout;

        await _uow.SaveChangesAsync(cancellationToken);

        var reloaded = await _uow.Repository<TournamentPlayer>().GetByKeyAsync(
            include: q => q
                .Include(tp => tp.Player)
                .Include(tp => tp.Group),
            asNoTracking: true,
            splitQuery: true,
            cancellationToken: cancellationToken,
            id);

        return (reloaded ?? existing).AdaptTraced<TournamentPlayerDto>(_mapper);
    }

    public async Task<IReadOnlyList<TournamentPlayerDto>> BulkUpdateAsync(
        IEnumerable<BulkUpdateTournamentPlayerDto> items,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        var itemList = items?.ToList() ?? new List<BulkUpdateTournamentPlayerDto>();
        if (itemList.Count == 0)
        {
            return Array.Empty<TournamentPlayerDto>();
        }

        var ids = itemList.Select(i => i.Id).Distinct().ToList();
        var existingPlayers = await _uow.Repository<TournamentPlayer>().GetAllAsync(
            include: q => q
                .Include(tp => tp.Tournament)
                .Include(tp => tp.Player)
                .Include(tp => tp.Group),
            predicate: tp => ids.Contains(tp.Id) && tp.Tournament.OwnerId == ownerId,
            splitQuery: true,
            asNoTracking: false,
            cancellationToken: cancellationToken);

        var playerMap = existingPlayers.ToDictionary(tp => tp.Id);

        if (playerMap.Count != ids.Count)
        {
            throw new InvalidOperationException("Mindestens ein Turnierspieler wurde nicht gefunden oder Zugriff verweigert.");
        }

        var groupIds = itemList
            .Where(i => i.GroupId.HasValue)
            .Select(i => i.GroupId!.Value)
            .Distinct()
            .ToList();

        Dictionary<int, Group> groupsById = new();
        if (groupIds.Count > 0)
        {
            var groups = await _uow.Repository<Group>().GetAllAsync(
                predicate: g => groupIds.Contains(g.Id),
                cancellationToken: cancellationToken);
            groupsById = groups.ToDictionary(g => g.Id);
        }

        foreach (var item in itemList)
        {
            var entity = playerMap[item.Id];
            if (item.GroupId.HasValue)
            {
                if (!groupsById.TryGetValue(item.GroupId.Value, out var group) ||
                    group.TournamentId != entity.TournamentId)
                {
                    throw new InvalidOperationException("Die ausgewählte Gruppe gehört nicht zu diesem Turnier.");
                }
            }

            entity.GroupId = item.GroupId;
            entity.IsQualifiedForKnockout = item.IsQualifiedForKnockout;
        }

        await _uow.SaveChangesAsync(cancellationToken);

        var updated = await _uow.Repository<TournamentPlayer>().GetAllAsync(
            include: q => q
                .Include(tp => tp.Player)
                .Include(tp => tp.Group),
            predicate: tp => ids.Contains(tp.Id),
            sortBy: nameof(TournamentPlayer.Id),
            splitQuery: true,
            cancellationToken: cancellationToken);

        return updated.AdaptTraced<List<TournamentPlayerDto>>(_mapper);
    }

    public async Task<bool> RemoveFromTournamentAsync(
        int id,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        if (!await _authService.HasTournamentPlayerAccessAsync(id, ownerId))
        {
            return false;
        }

        var hasMatches = await _uow.Repository<MatchParticipant>().AnyAsync(
            mp => mp.TournamentPlayerId == id,
            cancellationToken);

        if (hasMatches)
        {
            throw new InvalidOperationException("Der Spieler kann nicht entfernt werden, solange noch Matches für ihn im Turnier existieren.");
        }

        var deleted = await _uow.Repository<TournamentPlayer>().DeleteAsync(cancellationToken, id);
        if (deleted)
        {
            await _uow.SaveChangesAsync(cancellationToken);
        }

        return deleted;
    }
}
