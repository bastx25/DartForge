using DartForge.Contracts.MatchParticipants;

namespace DartForge.Api.Interfaces;

public interface IMatchParticipantService
{
    Task<IReadOnlyList<MatchParticipantDto>?> GetByMatchIdAsync(int matchId, string ownerId, CancellationToken cancellationToken = default);
    Task<(bool Found, bool HasAccess, MatchParticipantDto? Participant)> GetByIdAsync(int id, string ownerId, CancellationToken cancellationToken = default);
    Task<MatchParticipantDto?> CreateAsync(CreateMatchParticipantDto dto, string ownerId, CancellationToken cancellationToken = default);
    Task<(bool Found, bool HasAccess)> UpdateAsync(int id, UpdateMatchParticipantDto dto, string ownerId, CancellationToken cancellationToken = default);
    Task<(bool Found, bool HasAccess)> DeleteAsync(int id, string ownerId, CancellationToken cancellationToken = default);
}
