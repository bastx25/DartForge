using DartForge.Api.Infrastructure;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Brackets;
using DartForge.Contracts.Groups;
using DartForge.Contracts.Matches;
using DartForge.Contracts.Public;
using DartForge.Contracts.Tournaments;
using DartForge.EF.Models;
using DartForge.Shared.Enums;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace DartForge.Api.Services
{
    public class PublicTournamentService : IPublicTournamentService
    {
        private readonly IUnitOfWork _uow;
        private readonly IGroupEvaluationService _groupEvaluationService;
        private readonly IMapper _mapper;

        public PublicTournamentService(
            IUnitOfWork uow,
            IGroupEvaluationService groupEvaluationService,
            IMapper mapper)
        {
            _uow = uow;
            _groupEvaluationService = groupEvaluationService;
            _mapper = mapper;
        }

        public async Task<PublicTournamentDto?> GetTournamentByCodeAsync(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return null;

            var normalizedCode = code.Trim().ToUpperInvariant();

            var tournaments = await _uow.Repository<Tournament>().GetAllAsync(
                include: q => q.Include(t => t.Configurations),
                predicate: t => t.Code == normalizedCode,
                take: 1);

            var tournament = tournaments.FirstOrDefault();
            if (tournament == null) return null;

            return await BuildPublicTournamentDtoAsync(tournament);
        }

        public async Task<PublicTournamentDto?> GetTournamentByIdAsync(int id)
        {
            var tournament = await _uow.Repository<Tournament>().GetByKeyAsync(
                include: q => q.Include(t => t.Configurations),
                asNoTracking: true,
                splitQuery: false,
                CancellationToken.None,
                id);

            if (tournament == null) return null;

            return await BuildPublicTournamentDtoAsync(tournament);
        }

        private async Task<PublicTournamentDto> BuildPublicTournamentDtoAsync(Tournament tournament)
        {
            var groups = await _uow.Repository<Group>().GetAllAsync(
                include: q => q.Include(g => g.SourceGroup),
                predicate: g => g.TournamentId == tournament.Id,
                sortBy: nameof(Group.Sequence));

            var brackets = await _uow.Repository<Bracket>().GetAllAsync(
                predicate: b => b.TournamentId == tournament.Id,
                sortBy: nameof(Bracket.Sequence),
                descending: true);

            var latestConfig = tournament.Configurations
                .OrderByDescending(c => c.VersionNr)
                .FirstOrDefault();

            var totalMatches = await _uow.Repository<Match>().CountAsync(m =>
                (m.Group != null && m.Group.TournamentId == tournament.Id) ||
                (m.Bracket != null && m.Bracket.TournamentId == tournament.Id));

            return new PublicTournamentDto
            {
                Id = tournament.Id,
                Name = tournament.Name,
                Code = tournament.Code,
                Description = tournament.Description,
                Status = tournament.Status,
                StartDate = tournament.StartDate,
                TotalMatches = totalMatches,
                Config = latestConfig?.AdaptTraced<TournamentConfigDto>(_mapper),
                Groups = groups.AdaptTraced<List<GroupDto>>(_mapper),
                Brackets = brackets.AdaptTraced<List<BracketDto>>(_mapper)
            };
        }

        public async Task<IEnumerable<TournamentDto>> GetActivePublicTournamentsAsync()
        {
            var activeTournaments = await _uow.Repository<Tournament>().GetAllAsync(
                include: q => q.Include(t => t.Configurations),
                predicate: t => t.Status == TournamentStatus.InProgress || t.Status == TournamentStatus.Draft,
                sortBy: nameof(Tournament.StartDate),
                descending: true,
                take: 50);

            return activeTournaments.AdaptTraced<List<TournamentDto>>(_mapper);
        }

        public async Task<IReadOnlyList<MatchDto>?> GetGroupMatchesAsync(string code, int groupId, CancellationToken cancellationToken = default)
        {
            var tournament = await GetTournamentByCodeAsync(code);
            if (tournament is null || !tournament.Groups.Any(g => g.Id == groupId))
            {
                return null;
            }

            var matches = await _uow.Repository<Match>().GetAllAsync(
                include: q => q
                    .Include(m => m.Board)
                    .Include(m => m.Participants)
                        .ThenInclude(p => p.TournamentPlayer)
                            .ThenInclude(tp => tp.Player),
                predicate: m => m.GroupId == groupId,
                splitQuery: true,
                cancellationToken: cancellationToken);

            return matches.AdaptTraced<List<MatchDto>>(_mapper);
        }

        public async Task<GroupStandingsDto?> GetGroupStandingsAsync(
            string code,
            int groupId,
            CancellationToken cancellationToken = default)
        {
            var tournament = await GetTournamentByCodeAsync(code);
            if (tournament is null || !tournament.Groups.Any(g => g.Id == groupId))
            {
                return null;
            }

            return await _groupEvaluationService.GetGroupStandingsAsync(groupId, cancellationToken);
        }

        public async Task<IReadOnlyList<MatchDto>?> GetBracketMatchesAsync(string code, int bracketId, CancellationToken cancellationToken = default)
        {
            var tournament = await GetTournamentByCodeAsync(code);
            if (tournament is null || !tournament.Brackets.Any(b => b.Id == bracketId))
            {
                return null;
            }

            var matches = await _uow.Repository<Match>().GetAllAsync(
                include: q => q
                    .Include(m => m.Board)
                    .Include(m => m.Participants)
                        .ThenInclude(p => p.TournamentPlayer)
                            .ThenInclude(tp => tp.Player),
                predicate: m => m.BracketId == bracketId,
                splitQuery: true,
                cancellationToken: cancellationToken);

            return matches.AdaptTraced<List<MatchDto>>(_mapper);
        }
    }
}
