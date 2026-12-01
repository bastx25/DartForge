using DartForge.Contracts.Players;

namespace DartForge.Api.Interfaces;

public interface IPlayerService
{
    Task<IReadOnlyList<PlayerDto>> GetAllAsync(string ownerId, CancellationToken cancellationToken = default);
    Task<PlayerDto?> GetByIdAsync(int id, string ownerId, CancellationToken cancellationToken = default);
    Task<PlayerDto> CreateAsync(CreatePlayerDto dto, string ownerId, CancellationToken cancellationToken = default);
    Task<PlayerDto?> UpdateAsync(int id, UpdatePlayerDto dto, string ownerId, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, string ownerId, CancellationToken cancellationToken = default);
}
