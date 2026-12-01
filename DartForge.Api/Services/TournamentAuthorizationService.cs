using DartForge.Api.Infrastructure;
using DartForge.Api.Interfaces;
using DartForge.EF.Models;
using Microsoft.EntityFrameworkCore;

namespace DartForge.Api.Services
{
    public class TournamentAuthorizationService : ITournamentAuthorizationService
    {
        private readonly IUnitOfWork _uow;

        public TournamentAuthorizationService(IUnitOfWork uow)
        {
            _uow = uow;
        }

        public async Task<Tournament?> GetAuthorizedTournamentAsync(int tournamentId, string ownerId)
        {
            if (string.IsNullOrWhiteSpace(ownerId)) return null;

            var tournaments = await _uow.Repository<Tournament>().GetAllAsync(
                include: q => q.Include(t => t.Configurations),
                predicate: t => t.Id == tournamentId && t.OwnerId == ownerId,
                take: 1,
                asNoTracking: false);

            return tournaments.FirstOrDefault();
        }

        public async Task<bool> HasTournamentAccessAsync(int tournamentId, string ownerId)
        {
            if (string.IsNullOrWhiteSpace(ownerId)) return false;

            return await _uow.Repository<Tournament>()
                .AnyAsync(t => t.Id == tournamentId && t.OwnerId == ownerId);
        }

        public async Task<bool> HasGroupAccessAsync(int groupId, string ownerId)
        {
            if (string.IsNullOrWhiteSpace(ownerId)) return false;

            return await _uow.Repository<Group>()
                .AnyAsync(g => g.Id == groupId && g.Tournament.OwnerId == ownerId);
        }

        public async Task<bool> HasBracketAccessAsync(int bracketId, string ownerId)
        {
            if (string.IsNullOrWhiteSpace(ownerId)) return false;

            return await _uow.Repository<Bracket>()
                .AnyAsync(b => b.Id == bracketId && b.Tournament.OwnerId == ownerId);
        }

        public async Task<bool> HasMatchAccessAsync(int matchId, string ownerId)
        {
            if (string.IsNullOrWhiteSpace(ownerId)) return false;

            return await _uow.Repository<Match>()
                .AnyAsync(m => m.Id == matchId && (
                    (m.Group != null && m.Group.Tournament.OwnerId == ownerId) ||
                    (m.Bracket != null && m.Bracket.Tournament.OwnerId == ownerId)));
        }

        public async Task<bool> HasTournamentPlayerAccessAsync(int tournamentPlayerId, string ownerId)
        {
            if (string.IsNullOrWhiteSpace(ownerId)) return false;

            return await _uow.Repository<TournamentPlayer>()
                .AnyAsync(tp => tp.Id == tournamentPlayerId && tp.Tournament.OwnerId == ownerId);
        }

        public async Task<bool> HasPlayerAccessAsync(int playerId, string ownerId)
        {
            if (string.IsNullOrWhiteSpace(ownerId)) return false;

            return await _uow.Repository<Player>()
                .AnyAsync(p => p.Id == playerId && p.OwnerId == ownerId);
        }

        public async Task<bool> HasAllPlayersAccessAsync(IEnumerable<int> playerIds, string ownerId)
        {
            if (string.IsNullOrWhiteSpace(ownerId)) return false;

            var idList = playerIds?.Distinct().ToList() ?? new List<int>();
            if (idList.Count == 0) return true;

            var matchingCount = await _uow.Repository<Player>()
                .CountAsync(p => idList.Contains(p.Id) && p.OwnerId == ownerId);

            return matchingCount == idList.Count;
        }

        public async Task<bool> HasLocationAccessAsync(int locationId, string ownerId)
        {
            if (string.IsNullOrWhiteSpace(ownerId)) return false;

            return await _uow.Repository<Location>()
                .AnyAsync(l => l.Id == locationId && l.OwnerId == ownerId);
        }

        public async Task<bool> HasBoardAccessAsync(int boardId, string ownerId)
        {
            if (string.IsNullOrWhiteSpace(ownerId)) return false;

            return await _uow.Repository<Board>()
                .AnyAsync(b => b.Id == boardId && b.OwnerId == ownerId);
        }

        public async Task<int> GetActiveBoardsCountAsync(string ownerId)
        {
            if (string.IsNullOrWhiteSpace(ownerId)) return 0;

            return await _uow.Repository<Board>()
                .CountAsync(b => b.IsActive && b.OwnerId == ownerId);
        }

        public async Task<int> GetLocationsCountAsync(string ownerId)
        {
            if (string.IsNullOrWhiteSpace(ownerId)) return 0;

            return await _uow.Repository<Location>()
                .CountAsync(l => l.OwnerId == ownerId);
        }
    }
}
