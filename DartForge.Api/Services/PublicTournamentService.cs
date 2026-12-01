using DartForge.Api.Infrastructure;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Brackets;
using DartForge.Contracts.Groups;
using DartForge.Contracts.Public;
using DartForge.Contracts.Tournaments;
using DartForge.EF.DAL;
using DartForge.EF.Models;
using DartForge.Shared.Enums;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace DartForge.Api.Services
{
    public class PublicTournamentService : IPublicTournamentService
    {
        private readonly DFDbContext _context;
        private readonly IMapper _mapper;

        public PublicTournamentService(DFDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<PublicTournamentDto?> GetTournamentByCodeAsync(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return null;

            var normalizedCode = code.Trim().ToUpperInvariant();

            var tournament = await _context.Tournaments
                .Include(t => t.Configurations)
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Code == normalizedCode);

            if (tournament == null) return null;

            return await BuildPublicTournamentDtoAsync(tournament);
        }

        public async Task<PublicTournamentDto?> GetTournamentByIdAsync(int id)
        {
            var tournament = await _context.Tournaments
                .Include(t => t.Configurations)
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == id);

            if (tournament == null) return null;

            return await BuildPublicTournamentDtoAsync(tournament);
        }

        private async Task<PublicTournamentDto> BuildPublicTournamentDtoAsync(Tournament tournament)
        {
            var groups = await _context.Groups
                .Where(g => g.TournamentId == tournament.Id)
                .OrderBy(g => g.Sequence)
                .AsNoTracking()
                .ToListAsync();

            var brackets = await _context.Brackets
                .Where(b => b.TournamentId == tournament.Id)
                .OrderByDescending(b => b.Sequence)
                .AsNoTracking()
                .ToListAsync();

            var latestConfig = tournament.Configurations
                .OrderByDescending(c => c.VersionNr)
                .FirstOrDefault();

            return new PublicTournamentDto
            {
                Id = tournament.Id,
                Name = tournament.Name,
                Code = tournament.Code,
                Description = tournament.Description,
                Status = tournament.Status,
                StartDate = tournament.StartDate,
                Config = latestConfig?.AdaptTraced<TournamentConfigDto>(_mapper),
                Groups = groups.AdaptTraced<List<GroupDto>>(_mapper),
                Brackets = brackets.AdaptTraced<List<BracketDto>>(_mapper)
            };
        }

        public async Task<IEnumerable<TournamentDto>> GetActivePublicTournamentsAsync()
        {
            var activeTournaments = await _context.Tournaments
                .Include(t => t.Configurations)
                .Where(t => t.Status == TournamentStatus.InProgress || t.Status == TournamentStatus.Draft)
                .OrderByDescending(t => t.StartDate)
                .Take(50)
                .AsNoTracking()
                .ToListAsync();

            return activeTournaments.AdaptTraced<List<TournamentDto>>(_mapper);
        }
    }
}
