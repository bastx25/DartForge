using DartForge.Api.Infrastructure;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Locations;
using DartForge.EF.Models;
using MapsterMapper;

namespace DartForge.Api.Services;

public class LocationService : ILocationService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;

    public LocationService(IUnitOfWork uow, IMapper mapper)
    {
        _uow = uow;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<LocationDto>> GetAllAsync(string ownerId, CancellationToken cancellationToken = default)
    {
        var locations = await _uow.Repository<Location>().GetAllAsync(
            predicate: l => l.OwnerId == ownerId,
            cancellationToken: cancellationToken);

        return locations.AdaptTraced<List<LocationDto>>(_mapper);
    }

    public async Task<LocationDto?> GetByIdAsync(int id, string ownerId, CancellationToken cancellationToken = default)
    {
        var location = await _uow.Repository<Location>().GetByKeyAsync(cancellationToken, id);
        if (location is null || location.OwnerId != ownerId)
        {
            return null;
        }

        return location.AdaptTraced<LocationDto>(_mapper);
    }

    public async Task<LocationDto> CreateAsync(CreateLocationDto dto, string ownerId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var entity = dto.AdaptTraced<Location>(_mapper);
        entity.OwnerId = ownerId;

        var created = await _uow.Repository<Location>().AddAsync(entity, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return created.AdaptTraced<LocationDto>(_mapper);
    }

    public async Task<LocationDto?> UpdateAsync(int id, UpdateLocationDto dto, string ownerId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var existing = await _uow.Repository<Location>().GetByKeyAsync(cancellationToken, id);
        if (existing is null || existing.OwnerId != ownerId)
        {
            return null;
        }

        Location? updatedLocation = null;
        await _uow.Repository<Location>().UpdateAsync(entity =>
        {
            dto.AdaptTraced(entity, _mapper);
            updatedLocation = entity;
        }, cancellationToken, id);

        await _uow.SaveChangesAsync(cancellationToken);

        return updatedLocation!.AdaptTraced<LocationDto>(_mapper);
    }

    public async Task<bool> DeleteAsync(int id, string ownerId, CancellationToken cancellationToken = default)
    {
        var existing = await _uow.Repository<Location>().GetByKeyAsync(cancellationToken, id);
        if (existing is null || existing.OwnerId != ownerId)
        {
            return false;
        }

        var deleted = await _uow.Repository<Location>().DeleteAsync(cancellationToken, id);
        if (deleted)
        {
            await _uow.SaveChangesAsync(cancellationToken);
        }

        return deleted;
    }
}
