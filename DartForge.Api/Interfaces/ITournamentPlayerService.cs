using DartForge.Contracts.TournamentPlayers;

namespace DartForge.Api.Interfaces;

public interface ITournamentPlayerService
{
    Task<IReadOnlyList<TournamentPlayerDto>?> GetByTournamentIdAsync(int tournamentId, string ownerId, CancellationToken cancellationToken = default);
    Task<TournamentPlayerDto?> AddPlayerToTournamentAsync(CreateTournamentPlayerDto dto, string ownerId, CancellationToken cancellationToken = default);
    Task<TournamentPlayerDto?> UpdateAsync(int id, UpdateTournamentPlayerDto dto, string ownerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TournamentPlayerDto>> BulkUpdateAsync(IEnumerable<BulkUpdateTournamentPlayerDto> items, string ownerId, CancellationToken cancellationToken = default);
    Task<bool> RemoveFromTournamentAsync(int id, string ownerId, CancellationToken cancellationToken = default);
}
