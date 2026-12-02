using DartForge.Api.Infrastructure;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Groups;
using DartForge.Contracts.MatchMaker;
using DartForge.Contracts.TournamentPlayers;
using DartForge.Contracts.Tournaments;
using DartForge.EF.Models;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace DartForge.Api.Services;

public class TournamentService : ITournamentService
{
    private readonly IUnitOfWork _uow;
    private readonly ITournamentAuthorizationService _authService;
    private readonly ITournamentCodeGenerator _codeGenerator;
    private readonly IMatchMakerService _matchMakerService;
    private readonly ITournamentPlayerService _tournamentPlayerService;
    private readonly IMapper _mapper;

    public TournamentService(
        IUnitOfWork uow,
        ITournamentAuthorizationService authService,
        ITournamentCodeGenerator codeGenerator,
        IMatchMakerService matchMakerService,
        ITournamentPlayerService tournamentPlayerService,
        IMapper mapper)
    {
        _uow = uow;
        _authService = authService;
        _codeGenerator = codeGenerator;
        _matchMakerService = matchMakerService;
        _tournamentPlayerService = tournamentPlayerService;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<TournamentDto>> GetAllAsync(string ownerId, CancellationToken cancellationToken = default)
    {
        var tournaments = await _uow.Repository<Tournament>().GetAllAsync(
            include: q => q.Include(t => t.Configurations),
            predicate: t => t.OwnerId == ownerId,
            sortBy: nameof(Tournament.StartDate),
            descending: true,
            cancellationToken: cancellationToken);

        return tournaments.AdaptTraced<List<TournamentDto>>(_mapper);
    }

    public async Task<TournamentDetailDto?> GetByIdAsync(int id, string ownerId, CancellationToken cancellationToken = default)
    {
        var tournament = await _uow.Repository<Tournament>().GetByKeyAsync(
            include: q => q
                .Include(t => t.Location)
                .Include(t => t.Configurations)
                .Include(t => t.Groups)
                .Include(t => t.Brackets)
                .Include(t => t.TournamentPlayers),
            asNoTracking: true,
            splitQuery: true,
            cancellationToken: cancellationToken,
            id);

        if (tournament is null || tournament.OwnerId != ownerId)
        {
            return null;
        }

        var dto = tournament.AdaptTraced<TournamentDetailDto>(_mapper);
        var groupNamesById = dto.Groups.ToDictionary(g => g.Id, g => g.Name);
        foreach (var g in dto.Groups)
        {
            if (g.SourceGroupId.HasValue && groupNamesById.TryGetValue(g.SourceGroupId.Value, out var sourceName))
            {
                g.SourceGroupName = sourceName;
            }
        }

        return dto;
    }

    public async Task<TournamentDto> CreateAsync(CreateTournamentDto dto, string ownerId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            throw new InvalidOperationException("Der Turniername darf nicht leer sein.");
        }

        if (!await _authService.HasLocationAccessAsync(dto.LocationId, ownerId))
        {
            throw new InvalidOperationException("Der ausgewählte Austragungsort existiert nicht oder gehört nicht zu deinem Benutzerkonto.");
        }

        var entity = dto.AdaptTraced<Tournament>(_mapper);
        entity.OwnerId = ownerId;
        entity.Code = await _codeGenerator.GenerateUniqueTournamentCodeAsync();

        var initialConfig = dto.Config is not null
            ? dto.Config.AdaptTraced<TournamentConfig>(_mapper)
            : new TournamentConfig();
        initialConfig.VersionNr = 1;

        entity.Configurations.Add(initialConfig);

        var created = await _uow.Repository<Tournament>().AddAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return created.AdaptTraced<TournamentDto>(_mapper);
    }

    public async Task<TournamentDto?> UpdateAsync(int id, UpdateTournamentDto dto, string ownerId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            throw new InvalidOperationException("Der Turniername darf nicht leer sein.");
        }

        var existing = await _uow.Repository<Tournament>().GetByKeyAsync(
            include: q => q.Include(t => t.Configurations),
            asNoTracking: false,
            splitQuery: false,
            cancellationToken: cancellationToken,
            id);

        if (existing is null || existing.OwnerId != ownerId)
        {
            return null;
        }

        if (existing.Locationid != dto.LocationId &&
            !await _authService.HasLocationAccessAsync(dto.LocationId, ownerId))
        {
            throw new InvalidOperationException("Der ausgewählte Austragungsort existiert nicht oder gehört nicht zu deinem Benutzerkonto.");
        }

        dto.AdaptTraced(existing, _mapper);
        await _uow.SaveChangesAsync(cancellationToken);

        return existing.AdaptTraced<TournamentDto>(_mapper);
    }

    public async Task<bool> DeleteAsync(int id, string ownerId, CancellationToken cancellationToken = default)
    {
        var existing = await _uow.Repository<Tournament>().GetByKeyAsync(cancellationToken, id);
        if (existing is null || existing.OwnerId != ownerId)
        {
            return false;
        }

        // Clean up dependent Matches and GroupId references first because DFDbContext configures NoAction for SQL Server.
        var tournamentPlayers = await _uow.Repository<TournamentPlayer>().GetAllAsync(
            predicate: tp => tp.TournamentId == id && tp.GroupId != null,
            cancellationToken: cancellationToken,
            asNoTracking: false);

        foreach (var tp in tournamentPlayers)
        {
            tp.GroupId = null;
            tp.Group = null;
        }

        var matches = await _uow.Repository<Match>().GetAllAsync(
            predicate: m =>
                (m.Group != null && m.Group.TournamentId == id) ||
                (m.Bracket != null && m.Bracket.TournamentId == id),
            cancellationToken: cancellationToken,
            asNoTracking: false);

        if (matches.Count > 0)
        {
            _uow.Repository<Match>().RemoveRange(matches);
        }

        // Remove child tiebreaker groups before parent groups/tournament because SourceGroupId uses NoAction on SQL Server.
        var tiebreakerGroups = await _uow.Repository<Group>().GetAllAsync(
            predicate: g => g.TournamentId == id && (g.SourceGroupId != null || g.IsTiebreaker),
            cancellationToken: cancellationToken,
            asNoTracking: false);

        if (tiebreakerGroups.Count > 0)
        {
            _uow.Repository<Group>().RemoveRange(tiebreakerGroups);
        }

        if (matches.Count > 0 || tiebreakerGroups.Count > 0)
        {
            await _uow.SaveChangesAsync(cancellationToken);
        }

        var deleted = await _uow.Repository<Tournament>().DeleteAsync(cancellationToken, id);
        if (!deleted)
        {
            return false;
        }

        await _uow.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<TournamentConfigDto>?> GetConfigsAsync(
        int tournamentId,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        if (!await _authService.HasTournamentAccessAsync(tournamentId, ownerId))
        {
            return null;
        }

        var configs = await _uow.Repository<TournamentConfig>().GetAllAsync(
            predicate: c => c.TournamentId == tournamentId,
            sortBy: nameof(TournamentConfig.VersionNr),
            descending: true,
            cancellationToken: cancellationToken);

        return configs.AdaptTraced<List<TournamentConfigDto>>(_mapper);
    }

    public async Task<TournamentConfigDto?> AddConfigAsync(
        int tournamentId,
        CreateTournamentConfigDto dto,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (!await _authService.HasTournamentAccessAsync(tournamentId, ownerId))
        {
            return null;
        }

        var existingConfigs = await _uow.Repository<TournamentConfig>().GetAllAsync(
            predicate: c => c.TournamentId == tournamentId,
            cancellationToken: cancellationToken);

        var nextVersion = existingConfigs.Count > 0
            ? existingConfigs.Max(c => c.VersionNr) + 1
            : 1;

        var entity = dto.AdaptTraced<TournamentConfig>(_mapper);
        entity.TournamentId = tournamentId;
        entity.VersionNr = nextVersion;

        var created = await _uow.Repository<TournamentConfig>().AddAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return created.AdaptTraced<TournamentConfigDto>(_mapper);
    }

    public async Task<IReadOnlyList<GroupDto>?> GetGroupsAsync(
        int tournamentId,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        if (!await _authService.HasTournamentAccessAsync(tournamentId, ownerId))
        {
            return null;
        }

        var groups = await _uow.Repository<Group>().GetAllAsync(
            include: q => q.Include(g => g.SourceGroup),
            predicate: g => g.TournamentId == tournamentId,
            sortBy: nameof(Group.Sequence),
            cancellationToken: cancellationToken);

        return groups.AdaptTraced<List<GroupDto>>(_mapper);
    }

    public Task<IReadOnlyList<TournamentPlayerDto>?> GetPlayersAsync(
        int tournamentId,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        return _tournamentPlayerService.GetByTournamentIdAsync(tournamentId, ownerId, cancellationToken);
    }

    public async Task<bool> GenerateGroupsAsync(
        int tournamentId,
        GenerateGroupsDto dto,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (!await _authService.HasTournamentAccessAsync(tournamentId, ownerId))
        {
            return false;
        }

        if (dto.PlayerIds is not null && !await _authService.HasAllPlayersAccessAsync(dto.PlayerIds, ownerId))
        {
            throw new InvalidOperationException("Mindestens ein ausgewählter Spieler gehört nicht zu deinem Benutzerkonto.");
        }

        await _matchMakerService.GenerateGroupsAsync(tournamentId, dto);
        return true;
    }

    public async Task<bool> SaveManualGroupsAsync(
        int tournamentId,
        ManualGroupSetupDto dto,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (!await _authService.HasTournamentAccessAsync(tournamentId, ownerId))
        {
            return false;
        }

        var playerIds = dto.Groups?
            .SelectMany(g => g.PlayerIds)
            .Distinct()
            .ToList() ?? new List<int>();

        if (playerIds.Count > 0 && !await _authService.HasAllPlayersAccessAsync(playerIds, ownerId))
        {
            throw new InvalidOperationException("Mindestens ein ausgewählter Spieler gehört nicht zu deinem Benutzerkonto.");
        }

        await _matchMakerService.SaveManualGroupsAsync(tournamentId, dto);
        return true;
    }

    public async Task<bool> GenerateKnockoutAsync(
        int tournamentId,
        GenerateGroupsDto dto,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (!await _authService.HasTournamentAccessAsync(tournamentId, ownerId))
        {
            return false;
        }

        if (dto.PlayerIds is not null && !await _authService.HasAllPlayersAccessAsync(dto.PlayerIds, ownerId))
        {
            throw new InvalidOperationException("Mindestens ein ausgewählter Spieler gehört nicht zu deinem Benutzerkonto.");
        }

        await _matchMakerService.GenerateKnockoutAsync(tournamentId, dto);
        return true;
    }
}
