using DartForge.Contracts.Groups;
using DartForge.Contracts.MatchMaker;
using DartForge.Contracts.TournamentPlayers;
using DartForge.Contracts.Tournaments;

namespace DartForge.Api.Interfaces;

public interface ITournamentService
{
    Task<IReadOnlyList<TournamentDto>> GetAllAsync(string ownerId, CancellationToken cancellationToken = default);
    Task<TournamentDetailDto?> GetByIdAsync(int id, string ownerId, CancellationToken cancellationToken = default);
    Task<TournamentDto> CreateAsync(CreateTournamentDto dto, string ownerId, CancellationToken cancellationToken = default);
    Task<TournamentDto?> UpdateAsync(int id, UpdateTournamentDto dto, string ownerId, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, string ownerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TournamentConfigDto>?> GetConfigsAsync(int tournamentId, string ownerId, CancellationToken cancellationToken = default);
    Task<TournamentConfigDto?> AddConfigAsync(int tournamentId, CreateTournamentConfigDto dto, string ownerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GroupDto>?> GetGroupsAsync(int tournamentId, string ownerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TournamentPlayerDto>?> GetPlayersAsync(int tournamentId, string ownerId, CancellationToken cancellationToken = default);
    Task<bool> GenerateGroupsAsync(int tournamentId, GenerateGroupsDto dto, string ownerId, CancellationToken cancellationToken = default);
    Task<bool> SaveManualGroupsAsync(int tournamentId, ManualGroupSetupDto dto, string ownerId, CancellationToken cancellationToken = default);
    Task<bool> GenerateKnockoutAsync(int tournamentId, GenerateGroupsDto dto, string ownerId, CancellationToken cancellationToken = default);
}
