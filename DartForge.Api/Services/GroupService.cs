using DartForge.Api.Infrastructure;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Matches;
using DartForge.EF.Models;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace DartForge.Api.Services;

public class GroupService : IGroupService
{
    private readonly IRepository<Match> _matchRepo;
    private readonly IMapper _mapper;

    public GroupService(IRepository<Match> matchRepo, IMapper mapper)
    {
        _matchRepo = matchRepo;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<MatchDto>> GetMatchesByGroupIdAsync(int groupId, CancellationToken cancellationToken = default)
    {
        var matches = await _matchRepo.GetAllAsync(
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
}
