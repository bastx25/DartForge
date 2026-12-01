using DartForge.Api.Infrastructure;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Players;
using DartForge.EF.Models;
using MapsterMapper;

namespace DartForge.Api.Services;

public class PlayerService : IPlayerService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;

    public PlayerService(IUnitOfWork uow, IMapper mapper)
    {
        _uow = uow;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<PlayerDto>> GetAllAsync(string ownerId, CancellationToken cancellationToken = default)
    {
        var players = await _uow.Repository<Player>().GetAllAsync(
            predicate: p => p.OwnerId == ownerId,
            cancellationToken: cancellationToken);

        return players.AdaptTraced<List<PlayerDto>>(_mapper);
    }

    public async Task<PlayerDto?> GetByIdAsync(int id, string ownerId, CancellationToken cancellationToken = default)
    {
        var player = await _uow.Repository<Player>().GetByKeyAsync(cancellationToken, id);
        if (player is null || player.OwnerId != ownerId)
        {
            return null;
        }

        return player.AdaptTraced<PlayerDto>(_mapper);
    }

    public async Task<PlayerDto> CreateAsync(CreatePlayerDto dto, string ownerId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (string.IsNullOrWhiteSpace(dto.FirstName))
        {
            throw new InvalidOperationException("Der Vorname des Spielers darf nicht leer sein.");
        }

        var entity = dto.AdaptTraced<Player>(_mapper);
        entity.OwnerId = ownerId;

        var created = await _uow.Repository<Player>().AddAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return created.AdaptTraced<PlayerDto>(_mapper);
    }

    public async Task<PlayerDto?> UpdateAsync(int id, UpdatePlayerDto dto, string ownerId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (string.IsNullOrWhiteSpace(dto.FirstName))
        {
            throw new InvalidOperationException("Der Vorname des Spielers darf nicht leer sein.");
        }

        var existing = await _uow.Repository<Player>().GetByKeyAsync(cancellationToken, id);
        if (existing is null || existing.OwnerId != ownerId)
        {
            return null;
        }

        Player? updatedPlayer = null;
        await _uow.Repository<Player>().UpdateAsync(entity =>
        {
            dto.AdaptTraced(entity, _mapper);
            updatedPlayer = entity;
        }, cancellationToken, id);

        await _uow.SaveChangesAsync(cancellationToken);

        return updatedPlayer!.AdaptTraced<PlayerDto>(_mapper);
    }

    public async Task<bool> DeleteAsync(int id, string ownerId, CancellationToken cancellationToken = default)
    {
        var existing = await _uow.Repository<Player>().GetByKeyAsync(cancellationToken, id);
        if (existing is null || existing.OwnerId != ownerId)
        {
            return false;
        }

        var deleted = await _uow.Repository<Player>().DeleteAsync(cancellationToken, id);
        if (deleted)
        {
            await _uow.SaveChangesAsync(cancellationToken);
        }

        return deleted;
    }
}
