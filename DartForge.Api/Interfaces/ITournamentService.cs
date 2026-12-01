using DartForge.Contracts.Tournaments;

namespace DartForge.Api.Interfaces;

public interface ITournamentService
{
    Task<IReadOnlyList<TournamentDto>> GetAllAsync(string ownerId, CancellationToken cancellationToken = default);
    Task<TournamentDetailDto?> GetByIdAsync(int id, string ownerId, CancellationToken cancellationToken = default);
    Task<TournamentDto> CreateAsync(CreateTournamentDto dto, string ownerId, CancellationToken cancellationToken = default);
    Task<TournamentDto?> UpdateAsync(int id, UpdateTournamentDto dto, string ownerId, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, string ownerId, CancellationToken cancellationToken = default);
}
