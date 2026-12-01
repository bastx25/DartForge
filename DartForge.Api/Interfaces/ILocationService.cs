using DartForge.Contracts.Locations;

namespace DartForge.Api.Interfaces;

public interface ILocationService
{
    Task<IReadOnlyList<LocationDto>> GetAllAsync(string ownerId, CancellationToken cancellationToken = default);
    Task<LocationDto?> GetByIdAsync(int id, string ownerId, CancellationToken cancellationToken = default);
    Task<LocationDto> CreateAsync(CreateLocationDto dto, string ownerId, CancellationToken cancellationToken = default);
    Task<LocationDto?> UpdateAsync(int id, UpdateLocationDto dto, string ownerId, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, string ownerId, CancellationToken cancellationToken = default);
}
