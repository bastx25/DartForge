using DartForge.Contracts.Public;
using DartForge.Contracts.Tournaments;

namespace DartForge.Api.Interfaces
{
    public interface IPublicTournamentService
    {
        Task<PublicTournamentDto?> GetTournamentByCodeAsync(string code);
        Task<PublicTournamentDto?> GetTournamentByIdAsync(int id);
        Task<IEnumerable<TournamentDto>> GetActivePublicTournamentsAsync();
    }
}
