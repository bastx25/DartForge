using DartForge.Api.Infrastructure;
using DartForge.Api.Services;
using DartForge.Contracts.Boards;
using DartForge.Contracts.MatchMaker;
using DartForge.EF.DAL;
using DartForge.EF.Models;
using DartForge.Shared.Enums;
using Mapster;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace DartForge.Tests;

public class TiebreakerAndGroupEvaluationTests
{
    private static (
        DFDbContext Context,
        GroupEvaluationService EvalService,
        MatchMakerService MatchMaker,
        BoardAccessService BoardAccess,
        PublicTournamentService PublicService,
        TournamentService TournamentService) CreateSut()
    {
        var options = new DbContextOptionsBuilder<DFDbContext>()
            .UseInMemoryDatabase($"DartForgeTiebreakerTest_{Guid.NewGuid()}")
            .Options;

        var context = new DFDbContext(options);
        var uow = new UnitOfWork(context);
        var config = new TypeAdapterConfig();
        config.Scan(typeof(MappingConfig).Assembly);
        var mapper = new Mapper(config);

        var authService = new TournamentAuthorizationService(uow);
        var evalService = new GroupEvaluationService(uow);
        var boardService = new BoardService(uow, authService, mapper);
        var matchMaker = new MatchMakerService(uow, boardService, evalService);
        var boardAccess = new BoardAccessService(uow, matchMaker, mapper);
        var publicService = new PublicTournamentService(uow, evalService, mapper);
        var codeGen = new TournamentCodeGenerator(uow.Repository<Tournament>());
        var tpService = new TournamentPlayerService(uow, authService, mapper);
        var tournamentService = new TournamentService(uow, authService, codeGen, matchMaker, tpService, mapper);

        return (context, evalService, matchMaker, boardAccess, publicService, tournamentService);
    }

    private static async Task<(
        ApplicationUser Owner,
        Location Location,
        Board Board1,
        Board Board2,
        Tournament Tournament)> CreateBaseTournamentAsync(
        DFDbContext db,
        int qualifiersPerGroup = 1,
        int groupCount = 1)
    {
        var owner = new ApplicationUser
        {
            Id = $"owner-{Guid.NewGuid()}",
            UserName = "owner@test.local",
            Email = "owner@test.local",
            FirstName = "Owner"
        };
        var location = new Location { OwnerId = owner.Id, Name = "Vereinsheim" };
        var board1 = new Board { OwnerId = owner.Id, Location = location, Label = "Board 1", IsActive = true };
        var board2 = new Board { OwnerId = owner.Id, Location = location, Label = "Board 2", IsActive = true };

        var tournament = new Tournament
        {
            OwnerId = owner.Id,
            Location = location,
            Name = "Test Turnier",
            Code = $"T{Random.Shared.Next(1000, 9999)}",
            Status = TournamentStatus.InProgress,
            StartDate = DateTimeOffset.UtcNow
        };
        tournament.Configurations.Add(new TournamentConfig
        {
            VersionNr = 1,
            Mode = TournamentMode.GroupStageandKnockout,
            GroupCount = groupCount,
            QualifiersPerGroup = qualifiersPerGroup,
            MatchDurationMinutes = 20,
            BreakBetweenMatchesMinutes = 5,
            KnockoutDrawMode = KnockoutDrawMode.RankedSeeding
        });

        db.Users.Add(owner);
        db.Locations.Add(location);
        db.Boards.AddRange(board1, board2);
        db.Tournaments.Add(tournament);
        await db.SaveChangesAsync();

        return (owner, location, board1, board2, tournament);
    }

    private static TournamentPlayer AddPlayerToGroup(
        DFDbContext db,
        Tournament tournament,
        Group group,
        string firstName)
    {
        var player = new Player { OwnerId = tournament.OwnerId, FirstName = firstName };
        var tp = new TournamentPlayer { Tournament = tournament, Player = player, Group = group };
        db.Players.Add(player);
        db.TournamentPlayers.Add(tp);
        return tp;
    }

    private static Match AddCompletedGroupMatch(
        DFDbContext db,
        Group group,
        TournamentPlayer winner,
        int winnerScore,
        TournamentPlayer loser,
        int loserScore,
        Board? board = null)
    {
        var match = new Match
        {
            Group = group,
            Board = board,
            Status = MatchStatus.Completed,
            ActualStart = DateTimeOffset.UtcNow.AddMinutes(-20),
            ActualEnd = DateTimeOffset.UtcNow.AddMinutes(-5),
            Participants =
            {
                new MatchParticipant { TournamentPlayer = winner, Score = winnerScore, IsWinner = true },
                new MatchParticipant { TournamentPlayer = loser, Score = loserScore, IsWinner = false }
            }
        };
        db.Matches.Add(match);
        return match;
    }

    [Fact]
    public async Task Test1_NoTie_CreatesNoTiebreakerAndQualifiesTopPlayersDirectly()
    {
        var (db, _, matchMaker, _, _, _) = CreateSut();
        await using var _ = db;

        var (_, _, _, _, tournament) = await CreateBaseTournamentAsync(db, qualifiersPerGroup: 1, groupCount: 2);
        var groupA = new Group { Tournament = tournament, Sequence = 1, Name = "Gruppe A", QualifiersPerGroup = 1 };
        var groupB = new Group { Tournament = tournament, Sequence = 2, Name = "Gruppe B", QualifiersPerGroup = 1 };
        db.Groups.AddRange(groupA, groupB);

        var a1 = AddPlayerToGroup(db, tournament, groupA, "A1");
        var a2 = AddPlayerToGroup(db, tournament, groupA, "A2");
        var a3 = AddPlayerToGroup(db, tournament, groupA, "A3");
        var b1 = AddPlayerToGroup(db, tournament, groupB, "B1");
        var b2 = AddPlayerToGroup(db, tournament, groupB, "B2");

        // Group A: A1 wins 2, A2 wins 1, A3 wins 0 -> unambiguous
        AddCompletedGroupMatch(db, groupA, a1, 3, a2, 1);
        AddCompletedGroupMatch(db, groupA, a1, 3, a3, 0);
        AddCompletedGroupMatch(db, groupA, a2, 3, a3, 1);

        // Group B: B1 wins 1, B2 wins 0 -> unambiguous
        AddCompletedGroupMatch(db, groupB, b1, 3, b2, 0);
        await db.SaveChangesAsync();

        await matchMaker.GenerateKnockoutAsync(tournament.Id, new GenerateGroupsDto
        {
            GroupCount = 2,
            QualifiersPerGroup = 1
        });

        var allGroups = await db.Groups.Where(g => g.TournamentId == tournament.Id).ToListAsync();
        Assert.DoesNotContain(allGroups, g => g.IsTiebreaker);

        Assert.True(a1.IsQualifiedForKnockout);
        Assert.False(a2.IsQualifiedForKnockout);
        Assert.False(a3.IsQualifiedForKnockout);
        Assert.True(b1.IsQualifiedForKnockout);
        Assert.False(b2.IsQualifiedForKnockout);

        var brackets = await db.Brackets.Where(b => b.TournamentId == tournament.Id).ToListAsync();
        Assert.Single(brackets); // Finale between A1 and B1
    }

    [Fact]
    public async Task Test2_SingleGroupTieAtCutoff_CreatesOneTiebreakerGroupWithOneMatchAndHoldsKnockout()
    {
        var (db, evalService, matchMaker, _, _, _) = CreateSut();
        await using var _ = db;

        var (_, _, _, _, tournament) = await CreateBaseTournamentAsync(db, qualifiersPerGroup: 1, groupCount: 1);
        var groupA = new Group { Tournament = tournament, Sequence = 1, Name = "Gruppe A", QualifiersPerGroup = 1 };
        db.Groups.Add(groupA);

        var p1 = AddPlayerToGroup(db, tournament, groupA, "Spieler A");
        var p2 = AddPlayerToGroup(db, tournament, groupA, "Spieler B");
        var p3 = AddPlayerToGroup(db, tournament, groupA, "Spieler C");

        // Spieler A beats C 3:0, Spieler B beats C 3:0, and suppose p1 vs p2 didn't happen or let's make 1W each with identical diff:
        // Actually in 3-player RR: A beats C 3:1 (+2), B beats A 3:1 (wait no, if A>C 3:0, B>A 3:0, C>B 3:0 -> all 3 tie!)
        // For exact 2-player tie at cutoff (QualifiersPerGroup=1): A beats C 3:0 (+3), B beats C 3:0 (+3), and suppose 2-player group or C beat nobody and A/B both 1W +3?
        // In 2-player group where both beat a 3rd? No: 4 players! A beats C 3:0, A beats D 3:0 (+6, 6 legs); B beats C 3:0, B beats D 3:0 (+6, 6 legs); and A/B each 1W? No, A & B play each other unless 4 players:
        // Wait: 4 players -> A beats B 3:1, B beats C 3:1, C beats A 3:1? No, that's 3-way tie.
        // 4 players where A and B tie at 2W +2 Diff: A beats C 3:1 (+2), A beats D 3:1 (+2), B beats A 3:2 (+1)? No:
        // A beats B 3:2 (+1), A beats C 3:1 (+2), D beats A 3:1 (-2) -> A: 2W, +1 diff, 7 legs
        // B beats C 3:1 (+2), B beats D 3:1 (+2) -> B: 2W, +3 diff! Wait:
        // A beats C 3:0 (+3), A beats D 3:2 (+1), B beats A 3:2 (+1)? Let's verify:
        // Match 1: A 3:1 C (A +2, C -2)
        // Match 2: B 3:1 C (B +2, C -2)
        // Match 3: A 3:2 D (A +1, D -1)
        // Match 4: B 3:2 D (B +1, D -1)
        // Match 5: C 3:0 D (C +3, D -3)
        // Now A has 2W +3 diff (6:3), B has 2W +3 diff (6:3), C has 1W -1 diff, D has 0W -5 diff! (Both 2W, +3, 6 legs!)
        AddCompletedGroupMatch(db, groupA, p1, 3, p3, 1);
        AddCompletedGroupMatch(db, groupA, p2, 3, p3, 1);
        AddCompletedGroupMatch(db, groupA, p1, 3, AddPlayerToGroup(db, tournament, groupA, "Spieler D"), 2);
        var p4 = db.TournamentPlayers.Local.Last();
        AddCompletedGroupMatch(db, groupA, p2, 3, p4, 2);
        AddCompletedGroupMatch(db, groupA, p3, 3, p4, 0);
        await db.SaveChangesAsync();

        await matchMaker.GenerateKnockoutAsync(tournament.Id, new GenerateGroupsDto
        {
            GroupCount = 1,
            QualifiersPerGroup = 1
        });

        var tiebreakers = await db.Groups
            .Include(g => g.Matches)
                .ThenInclude(m => m.Participants)
            .Where(g => g.TournamentId == tournament.Id && g.IsTiebreaker)
            .ToListAsync();

        var tbGroup = Assert.Single(tiebreakers);
        Assert.Equal("Tiebreaker Gruppe A", tbGroup.Name);
        Assert.Equal(groupA.Id, tbGroup.SourceGroupId);
        Assert.True(tbGroup.IsTiebreaker);
        Assert.Equal(1, tbGroup.QualifiersPerGroup);

        // Exactly ONE tiebreaker match (not a new group phase)
        var tbMatch = Assert.Single(tbGroup.Matches);
        var participantIds = tbMatch.Participants.Select(p => p.TournamentPlayerId).OrderBy(x => x).ToList();
        Assert.Equal(new[] { p1.Id, p2.Id }.OrderBy(x => x), participantIds);

        // Original GroupId on TournamentPlayer MUST NOT be overwritten!
        Assert.Equal(groupA.Id, p1.GroupId);
        Assert.Equal(groupA.Id, p2.GroupId);
        Assert.False(p1.IsQualifiedForKnockout);
        Assert.False(p2.IsQualifiedForKnockout);

        // Knockout brackets must NOT be created while tiebreaker is open
        Assert.Empty(await db.Brackets.Where(b => b.TournamentId == tournament.Id).ToListAsync());

        // Standings evaluation reflects Tiebreaker erforderlich / läuft
        var standings = await evalService.GetGroupStandingsAsync(groupA.Id);
        Assert.NotNull(standings);
        Assert.True(standings.TiebreakerRequired);
        Assert.True(standings.HasPendingTiebreaker);
        Assert.Equal("Tiebreaker läuft", standings.TiebreakerStatusLabel);
    }

    [Fact]
    public async Task Test3_MultipleGroupsWithSeparateTies_CreatesIsolatedTiebreakersPerGroup()
    {
        var (db, _, matchMaker, _, _, _) = CreateSut();
        await using var _ = db;

        var (_, _, _, _, tournament) = await CreateBaseTournamentAsync(db, qualifiersPerGroup: 1, groupCount: 3);
        var groupA = new Group { Tournament = tournament, Sequence = 1, Name = "Gruppe A", QualifiersPerGroup = 1 };
        var groupB = new Group { Tournament = tournament, Sequence = 2, Name = "Gruppe B", QualifiersPerGroup = 1 };
        var groupC = new Group { Tournament = tournament, Sequence = 3, Name = "Gruppe C", QualifiersPerGroup = 1 };
        db.Groups.AddRange(groupA, groupB, groupC);

        // Group A: A and B tied (each 1W, +2, 3 legs; X has 0W)
        var pA = AddPlayerToGroup(db, tournament, groupA, "Spieler A");
        var pB = AddPlayerToGroup(db, tournament, groupA, "Spieler B");
        var pX = AddPlayerToGroup(db, tournament, groupA, "Spieler X");
        AddCompletedGroupMatch(db, groupA, pA, 3, pX, 1);
        AddCompletedGroupMatch(db, groupA, pB, 3, pX, 1);

        // Group B: C clearly ahead of D
        var pC = AddPlayerToGroup(db, tournament, groupB, "Spieler C");
        var pD = AddPlayerToGroup(db, tournament, groupB, "Spieler D");
        AddCompletedGroupMatch(db, groupB, pC, 3, pD, 0);

        // Group C: E and F tied (each 1W, +1, 3 legs; Y has 0W)
        var pE = AddPlayerToGroup(db, tournament, groupC, "Spieler E");
        var pF = AddPlayerToGroup(db, tournament, groupC, "Spieler F");
        var pY = AddPlayerToGroup(db, tournament, groupC, "Spieler Y");
        AddCompletedGroupMatch(db, groupC, pE, 3, pY, 2);
        AddCompletedGroupMatch(db, groupC, pF, 3, pY, 2);

        await db.SaveChangesAsync();

        await matchMaker.GenerateKnockoutAsync(tournament.Id, new GenerateGroupsDto
        {
            GroupCount = 3,
            QualifiersPerGroup = 1
        });

        var tiebreakers = await db.Groups
            .Include(g => g.Matches)
                .ThenInclude(m => m.Participants)
            .Where(g => g.TournamentId == tournament.Id && g.IsTiebreaker)
            .OrderBy(g => g.Sequence)
            .ToListAsync();

        // Must create TWO separate tiebreaker groups (A and C), NOT one combined group!
        Assert.Equal(2, tiebreakers.Count);

        var tbA = Assert.Single(tiebreakers, g => g.SourceGroupId == groupA.Id);
        Assert.Equal("Tiebreaker Gruppe A", tbA.Name);
        var tbAMatch = Assert.Single(tbA.Matches);
        Assert.Equal(
            new[] { pA.Id, pB.Id }.OrderBy(id => id),
            tbAMatch.Participants.Select(p => p.TournamentPlayerId).OrderBy(id => id));

        var tbC = Assert.Single(tiebreakers, g => g.SourceGroupId == groupC.Id);
        Assert.Equal("Tiebreaker Gruppe C", tbC.Name);
        var tbCMatch = Assert.Single(tbC.Matches);
        Assert.Equal(
            new[] { pE.Id, pF.Id }.OrderBy(id => id),
            tbCMatch.Participants.Select(p => p.TournamentPlayerId).OrderBy(id => id));

        // Direct qualifier C is already qualified; tied players remain unqualified; GroupId untouched
        Assert.True(pC.IsQualifiedForKnockout);
        Assert.False(pD.IsQualifiedForKnockout);
        Assert.False(pA.IsQualifiedForKnockout);
        Assert.False(pB.IsQualifiedForKnockout);
        Assert.False(pE.IsQualifiedForKnockout);
        Assert.False(pF.IsQualifiedForKnockout);
        Assert.Equal(groupA.Id, pA.GroupId);
        Assert.Equal(groupC.Id, pE.GroupId);

        // Boards assigned without time/board collision (2 boards exist -> parallel at same start or sequential)
        Assert.NotNull(tbAMatch.BoardId);
        Assert.NotNull(tbCMatch.BoardId);
        if (tbAMatch.BoardId == tbCMatch.BoardId)
        {
            Assert.NotEqual(tbAMatch.PlannedStart, tbCMatch.PlannedStart);
        }

        Assert.Empty(await db.Brackets.Where(b => b.TournamentId == tournament.Id).ToListAsync());
    }

    [Fact]
    public async Task Test4_TwoQualifiersPerGroup_ResolvesCutoffTieOnlyBetweenSecondAndThird()
    {
        var (db, _, matchMaker, _, _, _) = CreateSut();
        await using var _ = db;

        var (_, _, _, _, tournament) = await CreateBaseTournamentAsync(db, qualifiersPerGroup: 2, groupCount: 1);
        var groupA = new Group { Tournament = tournament, Sequence = 1, Name = "Gruppe A", QualifiersPerGroup = 2 };
        db.Groups.Add(groupA);

        var pA = AddPlayerToGroup(db, tournament, groupA, "Spieler A");
        var pB = AddPlayerToGroup(db, tournament, groupA, "Spieler B");
        var pC = AddPlayerToGroup(db, tournament, groupA, "Spieler C");
        var pD = AddPlayerToGroup(db, tournament, groupA, "Spieler D");

        // A wins all 3 (3W); B and C both beat D 3:1 and lose to A 1:3 (1W, 0 diff, 4 legs); D has 0W
        AddCompletedGroupMatch(db, groupA, pA, 3, pB, 1);
        AddCompletedGroupMatch(db, groupA, pA, 3, pC, 1);
        AddCompletedGroupMatch(db, groupA, pA, 3, pD, 0);
        AddCompletedGroupMatch(db, groupA, pB, 3, pD, 1);
        AddCompletedGroupMatch(db, groupA, pC, 3, pD, 1);
        await db.SaveChangesAsync();

        await matchMaker.GenerateKnockoutAsync(tournament.Id, new GenerateGroupsDto
        {
            GroupCount = 1,
            QualifiersPerGroup = 2
        });

        Assert.True(pA.IsQualifiedForKnockout);
        Assert.False(pB.IsQualifiedForKnockout);
        Assert.False(pC.IsQualifiedForKnockout);
        Assert.False(pD.IsQualifiedForKnockout);

        var tbGroup = await db.Groups
            .Include(g => g.Matches)
                .ThenInclude(m => m.Participants)
            .SingleAsync(g => g.TournamentId == tournament.Id && g.IsTiebreaker);

        Assert.Equal(1, tbGroup.QualifiersPerGroup);
        var tbMatch = Assert.Single(tbGroup.Matches);
        Assert.Equal(
            new[] { pB.Id, pC.Id }.OrderBy(id => id),
            tbMatch.Participants.Select(p => p.TournamentPlayerId).OrderBy(id => id));

        // Finish tiebreaker: C beats B
        var cPart = tbMatch.Participants.Single(p => p.TournamentPlayerId == pC.Id);
        var bPart = tbMatch.Participants.Single(p => p.TournamentPlayerId == pB.Id);
        cPart.Score = 3;
        cPart.IsWinner = true;
        bPart.Score = 1;
        bPart.IsWinner = false;
        tbMatch.Status = MatchStatus.Completed;
        await db.SaveChangesAsync();

        await matchMaker.GenerateKnockoutAsync(tournament.Id, new GenerateGroupsDto
        {
            GroupCount = 1,
            QualifiersPerGroup = 2
        });

        Assert.True(pA.IsQualifiedForKnockout);
        Assert.True(pC.IsQualifiedForKnockout);
        Assert.False(pB.IsQualifiedForKnockout);
        Assert.False(pD.IsQualifiedForKnockout);

        var finalBracket = await db.Brackets
            .Include(b => b.Matches)
                .ThenInclude(m => m.Participants)
            .SingleAsync(b => b.TournamentId == tournament.Id);

        var finalParticipants = finalBracket.Matches
            .SelectMany(m => m.Participants)
            .Select(p => p.TournamentPlayerId)
            .OrderBy(id => id)
            .ToList();
        Assert.Equal(new[] { pA.Id, pC.Id }.OrderBy(id => id), finalParticipants);
    }

    [Fact]
    public async Task Test5_SameWinsDifferentLegs_ResolvesWithoutTiebreakerAndIgnoresUnfinishedMatches()
    {
        var (db, evalService, matchMaker, _, _, _) = CreateSut();
        await using var _ = db;

        var (_, _, _, _, tournament) = await CreateBaseTournamentAsync(db, qualifiersPerGroup: 1, groupCount: 2);
        var groupA = new Group { Tournament = tournament, Sequence = 1, Name = "Gruppe A", QualifiersPerGroup = 1 };
        var groupB = new Group { Tournament = tournament, Sequence = 2, Name = "Gruppe B", QualifiersPerGroup = 1 };
        db.Groups.AddRange(groupA, groupB);

        var p1 = AddPlayerToGroup(db, tournament, groupA, "LegWinner");
        var p2 = AddPlayerToGroup(db, tournament, groupA, "LessLegs");
        var p3 = AddPlayerToGroup(db, tournament, groupA, "Third");
        var b1 = AddPlayerToGroup(db, tournament, groupB, "GroupB1");
        var b2 = AddPlayerToGroup(db, tournament, groupB, "GroupB2");

        // p1: 1W (3:0 => +3), p2: 1W (3:2 => +1)
        AddCompletedGroupMatch(db, groupA, p1, 3, p3, 0);
        AddCompletedGroupMatch(db, groupA, p2, 3, p3, 2);

        // Unfinished InProgress match with score 0:5 for p2 must NOT affect legs/standings!
        db.Matches.Add(new Match
        {
            Group = groupA,
            Status = MatchStatus.InProgress,
            Participants =
            {
                new MatchParticipant { TournamentPlayer = p2, Score = 5, IsWinner = false },
                new MatchParticipant { TournamentPlayer = p1, Score = 0, IsWinner = false }
            }
        });

        AddCompletedGroupMatch(db, groupB, b1, 3, b2, 0);
        await db.SaveChangesAsync();

        var standings = await evalService.GetGroupStandingsAsync(groupA.Id);
        Assert.NotNull(standings);
        Assert.False(standings.TiebreakerRequired);
        Assert.Equal(p1.PlayerId, standings.Standings[0].PlayerId);
        Assert.Equal(3, standings.Standings[0].LegDifference);
        Assert.Equal(p2.PlayerId, standings.Standings[1].PlayerId);
        Assert.Equal(1, standings.Standings[1].LegDifference);

        await matchMaker.GenerateKnockoutAsync(tournament.Id, new GenerateGroupsDto
        {
            GroupCount = 2,
            QualifiersPerGroup = 1
        });

        Assert.DoesNotContain(await db.Groups.ToListAsync(), g => g.IsTiebreaker);
        Assert.True(p1.IsQualifiedForKnockout);
        Assert.False(p2.IsQualifiedForKnockout);
    }

    [Fact]
    public async Task Test6_CompletingTiebreakerMatch_UpdatesQualificationStandingsAndKnockout()
    {
        var (db, _, matchMaker, boardAccess, publicService, _) = CreateSut();
        await using var _ = db;

        var (_, _, _, _, tournament) = await CreateBaseTournamentAsync(db, qualifiersPerGroup: 1, groupCount: 2);
        var groupA = new Group { Tournament = tournament, Sequence = 1, Name = "Gruppe A", QualifiersPerGroup = 1 };
        var groupB = new Group { Tournament = tournament, Sequence = 2, Name = "Gruppe B", QualifiersPerGroup = 1 };
        db.Groups.AddRange(groupA, groupB);

        var pA = AddPlayerToGroup(db, tournament, groupA, "Anna");
        var pB = AddPlayerToGroup(db, tournament, groupA, "Ben");
        var pX = AddPlayerToGroup(db, tournament, groupA, "Xaver");
        var pC = AddPlayerToGroup(db, tournament, groupB, "Clara");
        var pD = AddPlayerToGroup(db, tournament, groupB, "David");

        AddCompletedGroupMatch(db, groupA, pA, 3, pX, 1);
        AddCompletedGroupMatch(db, groupA, pB, 3, pX, 1);
        AddCompletedGroupMatch(db, groupB, pC, 3, pD, 0);
        await db.SaveChangesAsync();

        await matchMaker.GenerateKnockoutAsync(tournament.Id, new GenerateGroupsDto
        {
            GroupCount = 2,
            QualifiersPerGroup = 1
        });

        var tbGroup = await db.Groups
            .Include(g => g.Matches)
                .ThenInclude(m => m.Participants)
            .SingleAsync(g => g.TournamentId == tournament.Id && g.IsTiebreaker);

        var tbMatch = Assert.Single(tbGroup.Matches);
        var tbBoardId = tbMatch.BoardId!.Value;
        var partA = tbMatch.Participants.Single(p => p.TournamentPlayerId == pA.Id);
        var partB = tbMatch.Participants.Single(p => p.TournamentPlayerId == pB.Id);

        // Complete tiebreaker via BoardAccessService (Ben wins 3:2 over Anna)
        await boardAccess.StartMatchAsync(tbBoardId, tbMatch.Id);
        await boardAccess.FinishMatchAsync(tbBoardId, tbMatch.Id, new FinishBoardMatchDto
        {
            Participants = new List<FinishBoardMatchParticipantDto>
            {
                new() { ParticipantId = partA.Id, Score = 2 },
                new() { ParticipantId = partB.Id, Score = 3 }
            }
        });

        // Immediately after finishing match, qualification & original group standings reflect Ben as winner!
        Assert.True(pB.IsQualifiedForKnockout);
        Assert.False(pA.IsQualifiedForKnockout);
        Assert.True(pC.IsQualifiedForKnockout);

        var publicStandings = await publicService.GetGroupStandingsAsync(tournament.Code, groupA.Id);
        Assert.NotNull(publicStandings);
        Assert.False(publicStandings.TiebreakerRequired);
        Assert.Equal("Tiebreaker entschieden", publicStandings.TiebreakerStatusLabel);
        Assert.Equal(pB.PlayerId, publicStandings.Standings[0].PlayerId);
        Assert.Equal(1, publicStandings.Standings[0].Rank);
        Assert.True(publicStandings.Standings[0].IsQualifiedForKnockout);
        Assert.True(publicStandings.Standings[0].ResolvedViaTiebreaker);
        Assert.Equal(pA.PlayerId, publicStandings.Standings[1].PlayerId);
        Assert.Equal(2, publicStandings.Standings[1].Rank);
        Assert.False(publicStandings.Standings[1].IsQualifiedForKnockout);

        // Now GenerateKnockoutAsync builds KO bracket with Ben + Clara (NOT Anna)
        await matchMaker.GenerateKnockoutAsync(tournament.Id, new GenerateGroupsDto
        {
            GroupCount = 2,
            QualifiersPerGroup = 1
        });

        var bracket = await db.Brackets
            .Include(b => b.Matches)
                .ThenInclude(m => m.Participants)
            .SingleAsync(b => b.TournamentId == tournament.Id);

        var koPlayers = bracket.Matches
            .SelectMany(m => m.Participants)
            .Select(p => p.TournamentPlayerId)
            .OrderBy(id => id)
            .ToList();
        Assert.Equal(new[] { pB.Id, pC.Id }.OrderBy(id => id), koPlayers);
    }

    [Fact]
    public async Task Test7_RepeatedGeneration_IsIdempotentAndPreservesCompletedTiebreakers()
    {
        var (db, _, matchMaker, _, _, _) = CreateSut();
        await using var _ = db;

        var (_, _, _, _, tournament) = await CreateBaseTournamentAsync(db, qualifiersPerGroup: 1, groupCount: 2);
        var groupA = new Group { Tournament = tournament, Sequence = 1, Name = "Gruppe A", QualifiersPerGroup = 1 };
        var groupB = new Group { Tournament = tournament, Sequence = 2, Name = "Gruppe B", QualifiersPerGroup = 1 };
        db.Groups.AddRange(groupA, groupB);

        var pA = AddPlayerToGroup(db, tournament, groupA, "A");
        var pB = AddPlayerToGroup(db, tournament, groupA, "B");
        var pX = AddPlayerToGroup(db, tournament, groupA, "X");
        var pC = AddPlayerToGroup(db, tournament, groupB, "C");
        var pD = AddPlayerToGroup(db, tournament, groupB, "D");

        AddCompletedGroupMatch(db, groupA, pA, 3, pX, 0);
        AddCompletedGroupMatch(db, groupA, pB, 3, pX, 0);
        AddCompletedGroupMatch(db, groupB, pC, 3, pD, 1);
        await db.SaveChangesAsync();

        var options = new GenerateGroupsDto { GroupCount = 2, QualifiersPerGroup = 1 };

        // Call twice while tiebreaker is open -> still only 1 tiebreaker group & 1 match
        await matchMaker.GenerateKnockoutAsync(tournament.Id, options);
        await matchMaker.GenerateKnockoutAsync(tournament.Id, options);

        var tbGroups = await db.Groups
            .Include(g => g.Matches)
                .ThenInclude(m => m.Participants)
            .Where(g => g.TournamentId == tournament.Id && g.IsTiebreaker)
            .ToListAsync();
        Assert.Single(tbGroups);
        var tbMatch = Assert.Single(tbGroups[0].Matches);
        var tbMatchId = tbMatch.Id;

        // Complete tiebreaker
        var partA = tbMatch.Participants.Single(p => p.TournamentPlayerId == pA.Id);
        var partB = tbMatch.Participants.Single(p => p.TournamentPlayerId == pB.Id);
        partA.Score = 3;
        partA.IsWinner = true;
        partB.Score = 0;
        partB.IsWinner = false;
        tbMatch.Status = MatchStatus.Completed;
        await db.SaveChangesAsync();

        // Call twice after tiebreaker completed -> completed match preserved, no duplicates
        await matchMaker.GenerateKnockoutAsync(tournament.Id, options);
        await matchMaker.GenerateKnockoutAsync(tournament.Id, options);

        var tbGroupsAfter = await db.Groups
            .Include(g => g.Matches)
            .Where(g => g.TournamentId == tournament.Id && g.IsTiebreaker)
            .ToListAsync();
        Assert.Single(tbGroupsAfter);
        var preservedMatch = Assert.Single(tbGroupsAfter[0].Matches);
        Assert.Equal(tbMatchId, preservedMatch.Id);
        Assert.Equal(MatchStatus.Completed, preservedMatch.Status);
        Assert.True(pA.IsQualifiedForKnockout);
        Assert.False(pB.IsQualifiedForKnockout);
        Assert.True(pC.IsQualifiedForKnockout);
    }

    [Fact]
    public async Task Test8_ThreeWayTieAtCutoff_CreatesMinimalRoundRobinAndResolvesCleanly()
    {
        var (db, _, matchMaker, _, _, _) = CreateSut();
        await using var _ = db;

        var (_, _, _, _, tournament) = await CreateBaseTournamentAsync(db, qualifiersPerGroup: 1, groupCount: 2);
        var groupA = new Group { Tournament = tournament, Sequence = 1, Name = "Gruppe A", QualifiersPerGroup = 1 };
        var groupB = new Group { Tournament = tournament, Sequence = 2, Name = "Gruppe B", QualifiersPerGroup = 1 };
        db.Groups.AddRange(groupA, groupB);

        // 4 players in Group A: P1, P2, P3 all tie at 1W, 0 diff, 2 legs (rock-paper-scissors vs each other? Wait: P1>P2 3:2, P2>P3 3:2, P3>P1 3:2 => each 1W, 0 diff, 5 legs!; P4 loses to none / 0W against all)
        var p1 = AddPlayerToGroup(db, tournament, groupA, "P1");
        var p2 = AddPlayerToGroup(db, tournament, groupA, "P2");
        var p3 = AddPlayerToGroup(db, tournament, groupA, "P3");
        var p4 = AddPlayerToGroup(db, tournament, groupA, "P4");

        // Circular 3-way tie among P1, P2, P3 (each 2W, +3 diff, 8 legs); P4 loses 0:3 to all three
        AddCompletedGroupMatch(db, groupA, p1, 3, p2, 2);
        AddCompletedGroupMatch(db, groupA, p2, 3, p3, 2);
        AddCompletedGroupMatch(db, groupA, p3, 3, p1, 2);
        AddCompletedGroupMatch(db, groupA, p1, 3, p4, 0);
        AddCompletedGroupMatch(db, groupA, p2, 3, p4, 0);
        AddCompletedGroupMatch(db, groupA, p3, 3, p4, 0);

        var b1 = AddPlayerToGroup(db, tournament, groupB, "B1");
        var b2 = AddPlayerToGroup(db, tournament, groupB, "B2");
        AddCompletedGroupMatch(db, groupB, b1, 3, b2, 0);
        await db.SaveChangesAsync();

        var options = new GenerateGroupsDto { GroupCount = 2, QualifiersPerGroup = 1 };
        await matchMaker.GenerateKnockoutAsync(tournament.Id, options);

        var tbGroup = await db.Groups
            .Include(g => g.Matches)
                .ThenInclude(m => m.Participants)
            .SingleAsync(g => g.TournamentId == tournament.Id && g.IsTiebreaker);

        Assert.Equal("Tiebreaker Gruppe A", tbGroup.Name);
        Assert.Equal(groupA.Id, tbGroup.SourceGroupId);
        // 3 tied players -> 3 1v1 matches (P1 vs P2, P1 vs P3, P2 vs P3), P4 must NOT be included
        Assert.Equal(3, tbGroup.Matches.Count);
        var tbParticipants = tbGroup.Matches
            .SelectMany(m => m.Participants)
            .Select(p => p.TournamentPlayerId)
            .Distinct()
            .OrderBy(id => id)
            .ToList();
        Assert.Equal(new[] { p1.Id, p2.Id, p3.Id }.OrderBy(id => id), tbParticipants);
        Assert.DoesNotContain(p4.Id, tbParticipants);

        // Resolve: P2 wins both matches, P1 wins 1, P3 wins 0
        foreach (var match in tbGroup.Matches)
        {
            var mParts = match.Participants.ToList();
            var first = mParts[0];
            var second = mParts[1];
            bool firstWins =
                first.TournamentPlayerId == p2.Id ||
                (second.TournamentPlayerId != p2.Id && first.TournamentPlayerId == p1.Id);

            first.Score = firstWins ? 3 : 1;
            first.IsWinner = firstWins;
            second.Score = firstWins ? 1 : 3;
            second.IsWinner = !firstWins;
            match.Status = MatchStatus.Completed;
        }
        await db.SaveChangesAsync();

        await matchMaker.GenerateKnockoutAsync(tournament.Id, options);

        Assert.True(p2.IsQualifiedForKnockout);
        Assert.False(p1.IsQualifiedForKnockout);
        Assert.False(p3.IsQualifiedForKnockout);
        Assert.False(p4.IsQualifiedForKnockout);
        Assert.True(b1.IsQualifiedForKnockout);

        var finalBracket = await db.Brackets
            .Include(b => b.Matches)
                .ThenInclude(m => m.Participants)
            .SingleAsync(b => b.TournamentId == tournament.Id);
        Assert.Equal(
            new[] { p2.Id, b1.Id }.OrderBy(id => id),
            finalBracket.Matches.SelectMany(m => m.Participants).Select(p => p.TournamentPlayerId).OrderBy(id => id));
    }

    [Fact]
    public async Task DeleteTournament_WithTiebreakerGroups_SucceedsWithoutConstraintErrors()
    {
        var (db, _, matchMaker, _, _, tournamentService) = CreateSut();
        await using var _ = db;

        var (owner, _, _, _, tournament) = await CreateBaseTournamentAsync(db, qualifiersPerGroup: 1, groupCount: 1);
        var groupA = new Group { Tournament = tournament, Sequence = 1, Name = "Gruppe A", QualifiersPerGroup = 1 };
        db.Groups.Add(groupA);

        var p1 = AddPlayerToGroup(db, tournament, groupA, "A");
        var p2 = AddPlayerToGroup(db, tournament, groupA, "B");
        var p3 = AddPlayerToGroup(db, tournament, groupA, "C");
        AddCompletedGroupMatch(db, groupA, p1, 3, p3, 0);
        AddCompletedGroupMatch(db, groupA, p2, 3, p3, 0);
        await db.SaveChangesAsync();

        await matchMaker.GenerateKnockoutAsync(tournament.Id, new GenerateGroupsDto { GroupCount = 1, QualifiersPerGroup = 1 });
        Assert.True(await db.Groups.AnyAsync(g => g.TournamentId == tournament.Id && g.IsTiebreaker));

        var deleted = await tournamentService.DeleteAsync(tournament.Id, owner.Id);
        Assert.True(deleted);
        Assert.False(await db.Tournaments.AnyAsync(t => t.Id == tournament.Id));
        Assert.False(await db.Groups.AnyAsync(g => g.TournamentId == tournament.Id));
    }
}
