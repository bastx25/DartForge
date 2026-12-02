using DartForge.Contracts.MatchMaker;
using DartForge.EF.Models;

namespace DartForge.Api.Interfaces
{
    public interface IMatchMakerService
    {
        Task GenerateGroupsAsync(int tournamentId, GenerateGroupsDto options);
        Task SaveManualGroupsAsync(int tournamentId, ManualGroupSetupDto dto);
        Task GenerateKnockoutAsync(int tournamentId, GenerateGroupsDto options);
        Task AdvanceKnockoutAsync(int matchId);
        Task RefreshGroupQualificationsAsync(int groupId);
        Task AdvanceWinner(Match match);
    }
}
