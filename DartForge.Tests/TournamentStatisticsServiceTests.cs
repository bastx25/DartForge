using DartForge.Api.Infrastructure;
using DartForge.Api.Services;
using DartForge.EF.DAL;
using DartForge.EF.Models;
using DartForge.Shared.Enums;
using Mapster;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace DartForge.Tests;

public class TournamentStatisticsServiceTests
{
    private static (DFDbContext Context, TournamentStatisticsService Service) CreateSut()
    {
        var options = new DbContextOptionsBuilder<DFDbContext>()
            .UseInMemoryDatabase($"DartForgeStatsTest_{Guid.NewGuid()}")
            .Options;

        var context = new DFDbContext(options);
        var uow = new UnitOfWork(context);
        var config = new TypeAdapterConfig();
        config.Scan(typeof(MappingConfig).Assembly);
        var mapper = new Mapper(config);
        var groupEvalService = new GroupEvaluationService(uow);
        var service = new TournamentStatisticsService(uow, mapper, groupEvalService);

        return (context, service);
    }

    private static ApplicationUser CreateUser(string id, string email) => new()
    {
        Id = id,
        UserName = email,
        Email = email,
        FirstName = "Test",
        LastName = "Owner"
    };

    [Fact]
    public async Task GetTournamentStatisticsAsync_ComputesOverviewPlayersAndResultsAccurately()
    {
        var (db, service) = CreateSut();
        await using var _ = db;

        var owner = CreateUser("owner-1", "owner1@test.local");
        var location = new Location { OwnerId = owner.Id, Name = "Vereinsheim" };
        var board1 = new Board { OwnerId = owner.Id, Location = location, Label = "Board 1", IsActive = true };
        db.Users.Add(owner);
        db.Locations.Add(location);
        db.Boards.Add(board1);

        var p1 = new Player { OwnerId = owner.Id, FirstName = "Anna", LastName = "Arrow", Nickname = "Ace" };
        var p2 = new Player { OwnerId = owner.Id, FirstName = "Ben", LastName = "Bull" };
        var p3 = new Player { OwnerId = owner.Id, FirstName = "Clara", LastName = "Checkout" };
        var p4 = new Player { OwnerId = owner.Id, FirstName = "David", LastName = "Double" };
        db.Players.AddRange(p1, p2, p3, p4);

        var tournament = new Tournament
        {
            OwnerId = owner.Id,
            Location = location,
            Name = "Frühjahrsturnier",
            Code = "TEST01",
            Status = TournamentStatus.InProgress,
            StartDate = DateTimeOffset.UtcNow
        };
        tournament.Configurations.Add(new TournamentConfig
        {
            VersionNr = 1,
            Mode = TournamentMode.GroupStage,
            GroupCount = 1,
            QualifiersPerGroup = 2
        });
        tournament.Configurations.Add(new TournamentConfig
        {
            VersionNr = 2,
            Mode = TournamentMode.GroupStageandKnockout,
            GroupCount = 1,
            QualifiersPerGroup = 2
        });

        var groupA = new Group { Tournament = tournament, Sequence = 1, Name = "Gruppe A", QualifiersPerGroup = 2 };
        var bracketFinal = new Bracket
        {
            Tournament = tournament,
            Sequence = 1,
            Name = "Finale",
            Status = BracketStatus.InProgress,
            PlannedStart = DateTimeOffset.UtcNow
        };
        db.Tournaments.Add(tournament);
        db.Groups.Add(groupA);
        db.Brackets.Add(bracketFinal);

        var tp1 = new TournamentPlayer { Tournament = tournament, Player = p1, Group = groupA, IsQualifiedForKnockout = true };
        var tp2 = new TournamentPlayer { Tournament = tournament, Player = p2, Group = groupA, IsQualifiedForKnockout = true };
        var tp3 = new TournamentPlayer { Tournament = tournament, Player = p3, Group = groupA, IsQualifiedForKnockout = false };
        var tp4 = new TournamentPlayer { Tournament = tournament, Player = p4, Group = groupA, IsQualifiedForKnockout = false };
        db.TournamentPlayers.AddRange(tp1, tp2, tp3, tp4);

        var start = DateTimeOffset.UtcNow.AddMinutes(-30);
        // Completed group match 1: Anna 3 : 0 Ben (clean sweep, 10 min)
        var m1 = new Match
        {
            Group = groupA,
            Board = board1,
            Status = MatchStatus.Completed,
            ActualStart = start,
            ActualEnd = start.AddMinutes(10),
            Participants =
            {
                new MatchParticipant { TournamentPlayer = tp1, Score = 3, IsWinner = true },
                new MatchParticipant { TournamentPlayer = tp2, Score = 0, IsWinner = false }
            }
        };
        // Completed group match 2: Ben 3 : 2 Clara (close match, 20 min, nullable BoardId)
        var m2 = new Match
        {
            Group = groupA,
            BoardId = null,
            Status = MatchStatus.Completed,
            ActualStart = start,
            ActualEnd = start.AddMinutes(20),
            Participants =
            {
                new MatchParticipant { TournamentPlayer = tp2, Score = 3, IsWinner = true },
                new MatchParticipant { TournamentPlayer = tp3, Score = 2, IsWinner = false }
            }
        };
        // InProgress group match 3 (BoardId null)
        var m3 = new Match
        {
            Group = groupA,
            BoardId = null,
            Status = MatchStatus.InProgress,
            ActualStart = start,
            Participants =
            {
                new MatchParticipant { TournamentPlayer = tp1, Score = 1, IsWinner = false },
                new MatchParticipant { TournamentPlayer = tp3, Score = 1, IsWinner = false }
            }
        };
        // Scheduled group match 4
        var m4 = new Match
        {
            Group = groupA,
            Board = board1,
            Status = MatchStatus.Scheduled,
            Participants =
            {
                new MatchParticipant { TournamentPlayer = tp3, Score = 0, IsWinner = false },
                new MatchParticipant { TournamentPlayer = tp4, Score = 0, IsWinner = false }
            }
        };
        // Cancelled match 5 (not counted as open/playable)
        var m5 = new Match
        {
            Group = groupA,
            BoardId = null,
            Status = MatchStatus.Cancelled,
            Participants =
            {
                new MatchParticipant { TournamentPlayer = tp2, Score = 0, IsWinner = false },
                new MatchParticipant { TournamentPlayer = tp4, Score = 0, IsWinner = false }
            }
        };
        // Completed Final match: Anna 3 : 2 Ben (same score distribution or 3:2)
        var m6 = new Match
        {
            Bracket = bracketFinal,
            Board = board1,
            Status = MatchStatus.Completed,
            ActualStart = start,
            ActualEnd = start.AddMinutes(15),
            Participants =
            {
                new MatchParticipant { TournamentPlayer = tp1, Score = 3, IsWinner = true },
                new MatchParticipant { TournamentPlayer = tp2, Score = 2, IsWinner = false }
            }
        };
        db.Matches.AddRange(m1, m2, m3, m4, m5, m6);
        await db.SaveChangesAsync();

        var stats = await service.GetTournamentStatisticsAsync(tournament.Id, owner.Id);

        Assert.NotNull(stats);
        Assert.Equal(TournamentMode.GroupStageandKnockout, stats.Overview.Mode);
        Assert.Equal(4, stats.Overview.TotalPlayers);
        Assert.Equal(2, stats.Overview.QualifiedPlayers);
        Assert.Equal(1, stats.Overview.TotalGroups);
        Assert.Equal(0, stats.Overview.TiebreakerGroups);
        Assert.Equal(1, stats.Overview.TotalBrackets);

        // 6 regular matches: 3 completed, 2 open (1 scheduled, 1 in progress), 1 cancelled
        Assert.Equal(6, stats.Overview.TotalMatches);
        Assert.Equal(3, stats.Overview.CompletedMatches);
        Assert.Equal(2, stats.Overview.OpenMatches);
        Assert.Equal(1, stats.Overview.NotStartedMatches);
        Assert.Equal(1, stats.Overview.InProgressMatches);
        Assert.Equal(1, stats.Overview.CancelledMatches);
        Assert.Equal(0, stats.Overview.ByeMatches);
        // m2 (completed, no board) + m3 (in progress, no board); m5 is cancelled so excluded
        Assert.Equal(2, stats.Overview.MatchesWithoutBoard);
        // Playable = 6 - 1 cancelled = 5; 3/5 = 60.0%
        Assert.Equal(60.0, stats.Overview.ProgressPercentage);

        Assert.Equal(5, stats.Overview.GroupMatchesTotal);
        Assert.Equal(2, stats.Overview.GroupMatchesCompleted);
        Assert.Equal(1, stats.Overview.BracketMatchesTotal);
        Assert.Equal(1, stats.Overview.BracketMatchesCompleted);

        // Player highlights
        var topWinner = Assert.Single(stats.MostWinsPlayers);
        Assert.Equal(p1.Id, topWinner.PlayerId);
        Assert.Equal("Anna 'Ace' Arrow", topWinner.PlayerName);
        Assert.Equal(2, topWinner.Wins);
        Assert.Equal(100.0, topWinner.WinRate);
        Assert.Equal(6, topWinner.LegsWon);
        Assert.Equal(2, topWinner.LegsLost);
        Assert.Equal(4, topWinner.LegDifference);

        var mostLosses = Assert.Single(stats.MostLossesPlayers);
        Assert.Equal(p2.Id, mostLosses.PlayerId);
        Assert.Equal(2, mostLosses.Losses);

        // Player with 0 completed matches (David) is still listed with 1 open match
        var david = stats.Players.Single(p => p.PlayerId == p4.Id);
        Assert.Equal(0, david.MatchesPlayed);
        Assert.Equal(1, david.OpenMatches);
        Assert.Equal(0, david.Wins);
        Assert.Equal(0.0, david.WinRate);

        // Result statistics
        Assert.Equal(3, stats.Results.CompletedMatches);
        Assert.Equal(3, stats.Results.TotalWins);
        Assert.Equal(3, stats.Results.TotalLosses);
        Assert.Equal(1.0, stats.Results.WinLossRatio);
        Assert.Equal(13, stats.Results.TotalLegsPlayed); // (3+0)+(3+2)+(3+2)
        Assert.Equal(3, stats.Results.HighestWinningScore);
        Assert.Equal(5, stats.Results.HighestTotalLegsInMatch);
        Assert.Equal(1, stats.Results.CleanSweeps);
        Assert.Equal(2, stats.Results.CloseMatches);
        Assert.Equal(15.0, stats.Results.AverageMatchDurationMinutes);

        Assert.Equal(2, stats.Results.ScoreDistributions.Count);
        Assert.Equal("3 : 2", stats.Results.ScoreDistributions[0].ScoreLabel);
        Assert.Equal(2, stats.Results.ScoreDistributions[0].Count);
        Assert.Equal("3 : 0", stats.Results.ScoreDistributions[1].ScoreLabel);
        Assert.Equal(1, stats.Results.ScoreDistributions[1].Count);
    }

    [Fact]
    public async Task GetGroupStatisticsAsync_SortsStandingsByExistingTiebreakerRulesAndHandlesTiebreakerReassignment()
    {
        var (db, service) = CreateSut();
        await using var _ = db;

        var owner = CreateUser("owner-1", "owner@test.local");
        var location = new Location { OwnerId = owner.Id, Name = "Club" };
        db.Users.Add(owner);
        db.Locations.Add(location);

        var p1 = new Player { OwnerId = owner.Id, FirstName = "Alpha" };
        var p2 = new Player { OwnerId = owner.Id, FirstName = "Bravo" };
        var p3 = new Player { OwnerId = owner.Id, FirstName = "Charlie" };
        db.Players.AddRange(p1, p2, p3);

        var tournament = new Tournament { OwnerId = owner.Id, Location = location, Name = "Cup", Code = "GRP01" };
        var groupA = new Group { Tournament = tournament, Sequence = 1, Name = "Gruppe A", QualifiersPerGroup = 1 };
        var tiebreakerGroup = new Group { Tournament = tournament, Sequence = 2, Name = "Tiebreaker", QualifiersPerGroup = 1 };
        db.Tournaments.Add(tournament);
        db.Groups.AddRange(groupA, tiebreakerGroup);

        // Simulate p2 having been moved to Tiebreaker group while still having played in Gruppe A
        var tp1 = new TournamentPlayer { Tournament = tournament, Player = p1, Group = groupA, IsQualifiedForKnockout = true };
        var tp2 = new TournamentPlayer { Tournament = tournament, Player = p2, Group = tiebreakerGroup, IsQualifiedForKnockout = false };
        var tp3 = new TournamentPlayer { Tournament = tournament, Player = p3, Group = groupA, IsQualifiedForKnockout = false };
        db.TournamentPlayers.AddRange(tp1, tp2, tp3);

        // Alpha beats Charlie 3:0 (+3), Bravo beats Alpha 3:2 (+1 for Bravo, -1 for Alpha -> Alpha +2, Bravo +1),
        // Charlie beats Bravo 3:2 (Alpha: 1W diff +2; Bravo: 1W diff 0; Charlie: 1W diff -2)
        db.Matches.AddRange(
            new Match
            {
                Group = groupA,
                Status = MatchStatus.Completed,
                Participants =
                {
                    new MatchParticipant { TournamentPlayer = tp1, Score = 3, IsWinner = true },
                    new MatchParticipant { TournamentPlayer = tp3, Score = 0, IsWinner = false }
                }
            },
            new Match
            {
                Group = groupA,
                Status = MatchStatus.Completed,
                Participants =
                {
                    new MatchParticipant { TournamentPlayer = tp2, Score = 3, IsWinner = true },
                    new MatchParticipant { TournamentPlayer = tp1, Score = 2, IsWinner = false }
                }
            },
            new Match
            {
                Group = groupA,
                Status = MatchStatus.Completed,
                Participants =
                {
                    new MatchParticipant { TournamentPlayer = tp3, Score = 3, IsWinner = true },
                    new MatchParticipant { TournamentPlayer = tp2, Score = 2, IsWinner = false }
                }
            });

        await db.SaveChangesAsync();

        var groupStats = await service.GetGroupStatisticsAsync(tournament.Id, groupA.Id, owner.Id);

        Assert.NotNull(groupStats);
        Assert.Equal("Gruppe A", groupStats.GroupName);
        Assert.Equal(3, groupStats.PlayerCount);
        Assert.Equal(3, groupStats.TotalMatches);
        Assert.Equal(3, groupStats.CompletedMatches);
        Assert.Equal(0, groupStats.OpenMatches);
        Assert.Equal(100.0, groupStats.ProgressPercentage);
        Assert.Equal(3, groupStats.MatchesWithoutBoard);

        // Standings order: Wins (all 1), then LegDifference (Alpha +2, Bravo 0, Charlie -2)
        Assert.Equal(3, groupStats.Standings.Count);
        Assert.Equal(p1.Id, groupStats.Standings[0].PlayerId);
        Assert.Equal(1, groupStats.Standings[0].Rank);
        Assert.Equal(2, groupStats.Standings[0].LegDifference);
        Assert.Equal(p2.Id, groupStats.Standings[1].PlayerId);
        Assert.Equal(2, groupStats.Standings[1].Rank);
        Assert.Equal(0, groupStats.Standings[1].LegDifference);
        Assert.Equal(p3.Id, groupStats.Standings[2].PlayerId);
        Assert.Equal(3, groupStats.Standings[2].Rank);
        Assert.Equal(-2, groupStats.Standings[2].LegDifference);

        var top = Assert.Single(groupStats.TopPlayers);
        Assert.Equal(p1.Id, top.PlayerId);
        var qualified = Assert.Single(groupStats.QualifiedPlayers);
        Assert.Equal(p1.Id, qualified.PlayerId);
    }

    [Fact]
    public async Task GetBracketStatisticsAsync_ExcludesByesFromRegularMatchesAndTracksAdvancement()
    {
        var (db, service) = CreateSut();
        await using var _ = db;

        var owner = CreateUser("owner-1", "owner@test.local");
        var location = new Location { OwnerId = owner.Id, Name = "Hall" };
        var board1 = new Board { OwnerId = owner.Id, Location = location, Label = "B1", IsActive = true };
        db.Users.Add(owner);
        db.Locations.Add(location);
        db.Boards.Add(board1);

        var p1 = new Player { OwnerId = owner.Id, FirstName = "Seed1" };
        var p2 = new Player { OwnerId = owner.Id, FirstName = "Seed2" };
        var p3 = new Player { OwnerId = owner.Id, FirstName = "Seed3" };
        db.Players.AddRange(p1, p2, p3);

        var tournament = new Tournament { OwnerId = owner.Id, Location = location, Name = "KO", Code = "KO01" };
        var semi = new Bracket
        {
            Tournament = tournament,
            Sequence = 2,
            Name = "Halbfinale",
            Status = BracketStatus.InProgress,
            PlannedStart = DateTimeOffset.UtcNow
        };
        var final = new Bracket
        {
            Tournament = tournament,
            Sequence = 1,
            Name = "Finale",
            Status = BracketStatus.Scheduled,
            PlannedStart = DateTimeOffset.UtcNow.AddHours(1)
        };
        db.Tournaments.Add(tournament);
        db.Brackets.AddRange(semi, final);

        var tp1 = new TournamentPlayer { Tournament = tournament, Player = p1, IsQualifiedForKnockout = true };
        var tp2 = new TournamentPlayer { Tournament = tournament, Player = p2, IsQualifiedForKnockout = true };
        var tp3 = new TournamentPlayer { Tournament = tournament, Player = p3, IsQualifiedForKnockout = true };
        db.TournamentPlayers.AddRange(tp1, tp2, tp3);

        // Semifinal match 1: Bye for Seed1 (1 participant, Completed, BoardId null)
        var semiBye = new Match
        {
            Bracket = semi,
            BoardId = null,
            Status = MatchStatus.Completed,
            Participants =
            {
                new MatchParticipant { TournamentPlayer = tp1, Score = 0, IsWinner = true }
            }
        };
        // Semifinal match 2: Scheduled regular match Seed2 vs Seed3 (BoardId null)
        var semiRegular = new Match
        {
            Bracket = semi,
            BoardId = null,
            Status = MatchStatus.Scheduled,
            Participants =
            {
                new MatchParticipant { TournamentPlayer = tp2, Score = 0, IsWinner = false },
                new MatchParticipant { TournamentPlayer = tp3, Score = 0, IsWinner = false }
            }
        };
        // Final match: Seed1 already advanced (1 participant, Scheduled, waiting for second finalist)
        var finalMatch = new Match
        {
            Bracket = final,
            Board = board1,
            Status = MatchStatus.Scheduled,
            Participants =
            {
                new MatchParticipant { TournamentPlayer = tp1, Score = 0, IsWinner = false }
            }
        };
        db.Matches.AddRange(semiBye, semiRegular, finalMatch);
        await db.SaveChangesAsync();

        var semiStats = await service.GetBracketStatisticsAsync(tournament.Id, semi.Id, owner.Id);
        var finalStats = await service.GetBracketStatisticsAsync(tournament.Id, final.Id, owner.Id);

        Assert.NotNull(semiStats);
        Assert.Equal(3, semiStats.ParticipantCount);
        Assert.Equal(1, semiStats.ByeMatches);
        Assert.Equal(1, semiStats.TotalMatches); // regular only
        Assert.Equal(2, semiStats.TotalEncounters); // 1 regular + 1 bye
        Assert.Equal(0, semiStats.CompletedMatches); // Bye must NOT count as completed regular match!
        Assert.Equal(1, semiStats.OpenMatches);
        Assert.Equal(1, semiStats.NotStartedMatches);
        Assert.Equal(1, semiStats.MatchesWithoutBoard); // Only regular match without board
        Assert.Equal(1, semiStats.DecidedEncounters); // 1 bye decided
        Assert.Equal(1, semiStats.PendingEncounters); // 1 regular open
        Assert.Equal(0.0, semiStats.ProgressPercentage); // 0 of 1 regular match completed!
        Assert.False(semiStats.IsFinalBracket);
        Assert.True(semiStats.HasNextBracket);
        Assert.Equal("Finale", semiStats.NextBracketName);
        Assert.Equal(1, semiStats.AdvancingWinnersCount);
        Assert.Equal(1, semiStats.AdvancedToNextBracketCount);
        Assert.Null(semiStats.Winner);
        Assert.Empty(semiStats.TopWinners); // Bye is not a regular win

        var seed1Stats = semiStats.Players.Single(p => p.PlayerId == p1.Id);
        Assert.Equal(0, seed1Stats.MatchesPlayed);
        Assert.Equal(0, seed1Stats.Wins);
        Assert.Equal(1, seed1Stats.Byes);

        // Final bracket waiting for second opponent
        Assert.NotNull(finalStats);
        Assert.True(finalStats.IsFinalBracket);
        Assert.False(finalStats.HasNextBracket);
        Assert.Null(finalStats.Winner);
        Assert.Equal(1, finalStats.ParticipantCount);
        Assert.Equal(2, finalStats.ExpectedSlots);
        Assert.Equal(1, finalStats.OpenParticipantSlots);
        Assert.Equal(1, finalStats.WaitingForOpponentsMatches);
        Assert.Equal(0, finalStats.ReadyToPlayMatches);
        Assert.Equal(0, finalStats.ByeMatches); // Scheduled 1-participant match is NOT a Bye!
    }

    [Fact]
    public async Task GetBracketStatisticsAsync_SetsWinnerWhenFinalBracketCompletes()
    {
        var (db, service) = CreateSut();
        await using var _ = db;

        var owner = CreateUser("owner-1", "owner@test.local");
        var location = new Location { OwnerId = owner.Id, Name = "Hall" };
        db.Users.Add(owner);
        db.Locations.Add(location);

        var p1 = new Player { OwnerId = owner.Id, FirstName = "Champ" };
        var p2 = new Player { OwnerId = owner.Id, FirstName = "RunnerUp" };
        db.Players.AddRange(p1, p2);

        var tournament = new Tournament { OwnerId = owner.Id, Location = location, Name = "Fin", Code = "FIN1" };
        var final = new Bracket
        {
            Tournament = tournament,
            Sequence = 1,
            Name = "Finale",
            Status = BracketStatus.Completed,
            PlannedStart = DateTimeOffset.UtcNow
        };
        db.Tournaments.Add(tournament);
        db.Brackets.Add(final);

        var tp1 = new TournamentPlayer { Tournament = tournament, Player = p1, IsQualifiedForKnockout = true };
        var tp2 = new TournamentPlayer { Tournament = tournament, Player = p2, IsQualifiedForKnockout = true };
        db.TournamentPlayers.AddRange(tp1, tp2);

        db.Matches.Add(new Match
        {
            Bracket = final,
            Status = MatchStatus.Completed,
            Participants =
            {
                new MatchParticipant { TournamentPlayer = tp1, Score = 4, IsWinner = true },
                new MatchParticipant { TournamentPlayer = tp2, Score = 2, IsWinner = false }
            }
        });
        await db.SaveChangesAsync();

        var stats = await service.GetBracketStatisticsAsync(tournament.Id, final.Id, owner.Id);

        Assert.NotNull(stats);
        Assert.True(stats.IsFinalBracket);
        Assert.NotNull(stats.Winner);
        Assert.Equal(p1.Id, stats.Winner.PlayerId);
        Assert.Equal(100.0, stats.ProgressPercentage);
        Assert.Single(stats.TopWinners);
    }

    [Fact]
    public async Task GetTournamentStatisticsAsync_HandlesEmptyTournamentWithoutGroupsBracketsOrMatches()
    {
        var (db, service) = CreateSut();
        await using var _ = db;

        var owner = CreateUser("owner-1", "owner@test.local");
        var location = new Location { OwnerId = owner.Id, Name = "Hall" };
        db.Users.Add(owner);
        db.Locations.Add(location);

        var tournament = new Tournament
        {
            OwnerId = owner.Id,
            Location = location,
            Name = "Neues Turnier",
            Code = "NEW1",
            Status = TournamentStatus.Draft,
            StartDate = DateTimeOffset.UtcNow
        };
        db.Tournaments.Add(tournament);
        await db.SaveChangesAsync();

        var stats = await service.GetTournamentStatisticsAsync(tournament.Id, owner.Id);

        Assert.NotNull(stats);
        Assert.Null(stats.Overview.Mode);
        Assert.Equal(0, stats.Overview.TotalPlayers);
        Assert.Equal(0, stats.Overview.TotalGroups);
        Assert.Equal(0, stats.Overview.TotalBrackets);
        Assert.Equal(0, stats.Overview.TotalMatches);
        Assert.Equal(0.0, stats.Overview.ProgressPercentage);
        Assert.Empty(stats.Players);
        Assert.Empty(stats.MostWinsPlayers);
        Assert.Empty(stats.MostLossesPlayers);
        Assert.Empty(stats.Results.ScoreDistributions);
        Assert.Null(stats.Results.WinLossRatio);
        Assert.Empty(stats.Groups);
        Assert.Empty(stats.Brackets);
    }

    [Fact]
    public async Task StatisticsQueries_EnforceOwnerIsolationAndTournamentScopedIds()
    {
        var (db, service) = CreateSut();
        await using var _ = db;

        var ownerA = CreateUser("owner-a", "a@test.local");
        var ownerB = CreateUser("owner-b", "b@test.local");
        var location = new Location { OwnerId = ownerA.Id, Name = "Hall" };
        db.Users.AddRange(ownerA, ownerB);
        db.Locations.Add(location);

        var tA1 = new Tournament { OwnerId = ownerA.Id, Location = location, Name = "A1", Code = "A1" };
        var tA2 = new Tournament { OwnerId = ownerA.Id, Location = location, Name = "A2", Code = "A2" };
        var tB = new Tournament { OwnerId = ownerB.Id, Location = location, Name = "B", Code = "B1" };
        db.Tournaments.AddRange(tA1, tA2, tB);

        var gA2 = new Group { Tournament = tA2, Sequence = 1, Name = "Gruppe A2", QualifiersPerGroup = 1 };
        var gB = new Group { Tournament = tB, Sequence = 1, Name = "Gruppe B", QualifiersPerGroup = 1 };
        var bA2 = new Bracket { Tournament = tA2, Sequence = 1, Name = "Finale A2", PlannedStart = DateTimeOffset.UtcNow };
        var bB = new Bracket { Tournament = tB, Sequence = 1, Name = "Finale B", PlannedStart = DateTimeOffset.UtcNow };
        db.Groups.AddRange(gA2, gB);
        db.Brackets.AddRange(bA2, bB);
        await db.SaveChangesAsync();

        // Unauthorized owner access
        Assert.Null(await service.GetTournamentStatisticsAsync(tA1.Id, ownerB.Id));
        Assert.Null(await service.GetTournamentStatisticsAsync(tA1.Id, ""));
        Assert.Null(await service.GetGroupStatisticsAsync(tB.Id, gB.Id, ownerA.Id));
        Assert.Null(await service.GetBracketStatisticsAsync(tB.Id, bB.Id, ownerA.Id));

        // Manipulated GroupId / BracketId belonging to another tournament of the same owner or another owner
        Assert.Null(await service.GetGroupStatisticsAsync(tA1.Id, gA2.Id, ownerA.Id));
        Assert.Null(await service.GetGroupStatisticsAsync(tA1.Id, gB.Id, ownerA.Id));
        Assert.Null(await service.GetBracketStatisticsAsync(tA1.Id, bA2.Id, ownerA.Id));
        Assert.Null(await service.GetBracketStatisticsAsync(tA1.Id, bB.Id, ownerA.Id));

        // Valid owner + matching tournament returns statistics
        Assert.NotNull(await service.GetGroupStatisticsAsync(tA2.Id, gA2.Id, ownerA.Id));
        Assert.NotNull(await service.GetBracketStatisticsAsync(tA2.Id, bA2.Id, ownerA.Id));
    }

    [Fact]
    public async Task GetTournamentStatisticsAsync_HandlesTournamentWithoutBracketsOrWithoutGroups()
    {
        var (db, service) = CreateSut();
        await using var _ = db;

        var owner = CreateUser("owner-1", "owner@test.local");
        var location = new Location { OwnerId = owner.Id, Name = "Hall" };
        db.Users.Add(owner);
        db.Locations.Add(location);

        var p1 = new Player { OwnerId = owner.Id, FirstName = "P1" };
        var p2 = new Player { OwnerId = owner.Id, FirstName = "P2" };
        db.Players.AddRange(p1, p2);

        // Tournament 1: Groups only, no Brackets
        var tGroupOnly = new Tournament { OwnerId = owner.Id, Location = location, Name = "GroupOnly", Code = "GO1" };
        var g = new Group { Tournament = tGroupOnly, Sequence = 1, Name = "Gruppe A", QualifiersPerGroup = 1 };
        var tp1 = new TournamentPlayer { Tournament = tGroupOnly, Player = p1, Group = g };
        var tp2 = new TournamentPlayer { Tournament = tGroupOnly, Player = p2, Group = g };
        db.Tournaments.Add(tGroupOnly);
        db.Groups.Add(g);
        db.TournamentPlayers.AddRange(tp1, tp2);
        db.Matches.Add(new Match
        {
            Group = g,
            Status = MatchStatus.Scheduled,
            Participants =
            {
                new MatchParticipant { TournamentPlayer = tp1, Score = 0, IsWinner = false },
                new MatchParticipant { TournamentPlayer = tp2, Score = 0, IsWinner = false }
            }
        });

        // Tournament 2: Brackets only, no Groups
        var tBracketOnly = new Tournament { OwnerId = owner.Id, Location = location, Name = "BracketOnly", Code = "BO1" };
        var b = new Bracket { Tournament = tBracketOnly, Sequence = 1, Name = "Finale", PlannedStart = DateTimeOffset.UtcNow };
        db.Tournaments.Add(tBracketOnly);
        db.Brackets.Add(b);
        await db.SaveChangesAsync();

        var groupOnlyStats = await service.GetTournamentStatisticsAsync(tGroupOnly.Id, owner.Id);
        Assert.NotNull(groupOnlyStats);
        Assert.Equal(1, groupOnlyStats.Overview.TotalGroups);
        Assert.Equal(0, groupOnlyStats.Overview.TotalBrackets);
        Assert.Empty(groupOnlyStats.Brackets);
        Assert.Equal(1, groupOnlyStats.Overview.OpenMatches);
        Assert.Equal(0, groupOnlyStats.Overview.CompletedMatches);

        // Group with 0 completed matches should have empty TopPlayers and 0% winRate
        var emptyMatchesGroup = await service.GetGroupStatisticsAsync(tGroupOnly.Id, g.Id, owner.Id);
        Assert.NotNull(emptyMatchesGroup);
        Assert.Empty(emptyMatchesGroup.TopPlayers);
        Assert.Equal(2, emptyMatchesGroup.Standings.Count);
        Assert.All(emptyMatchesGroup.Standings, row =>
        {
            Assert.Equal(0, row.MatchesPlayed);
            Assert.Equal(0.0, row.WinRate);
        });

        var bracketOnlyStats = await service.GetTournamentStatisticsAsync(tBracketOnly.Id, owner.Id);
        Assert.NotNull(bracketOnlyStats);
        Assert.Equal(0, bracketOnlyStats.Overview.TotalGroups);
        Assert.Equal(1, bracketOnlyStats.Overview.TotalBrackets);
        Assert.Empty(bracketOnlyStats.Groups);
        Assert.Single(bracketOnlyStats.Brackets);
    }

    [Fact]
    public async Task GetGroupStatisticsAsync_BreaksEqualWinsAndLegDifferenceByLegsWon_AndSerializesCamelCase()
    {
        var (db, service) = CreateSut();
        await using var _ = db;

        var owner = CreateUser("owner-1", "owner@test.local");
        var location = new Location { OwnerId = owner.Id, Name = "Hall" };
        db.Users.Add(owner);
        db.Locations.Add(location);

        var p1 = new Player { OwnerId = owner.Id, FirstName = "LowLegs" };
        var p2 = new Player { OwnerId = owner.Id, FirstName = "HighLegs" };
        var p3 = new Player { OwnerId = owner.Id, FirstName = "Opp" };
        db.Players.AddRange(p1, p2, p3);

        var tournament = new Tournament { OwnerId = owner.Id, Location = location, Name = "TieTest", Code = "TT1" };
        var group = new Group { Tournament = tournament, Sequence = 1, Name = "Gruppe A", QualifiersPerGroup = 1 };
        var tp1 = new TournamentPlayer { Tournament = tournament, Player = p1, Group = group };
        var tp2 = new TournamentPlayer { Tournament = tournament, Player = p2, Group = group };
        var tp3 = new TournamentPlayer { Tournament = tournament, Player = p3, Group = group };
        db.Tournaments.Add(tournament);
        db.Groups.Add(group);
        db.TournamentPlayers.AddRange(tp1, tp2, tp3);

        // Both p1 and p2 win 1 match with +1 diff, but p2 won 3:2 (3 legs) vs p1 won 2:1 (2 legs)
        db.Matches.AddRange(
            new Match
            {
                Group = group,
                Status = MatchStatus.Completed,
                Participants =
                {
                    new MatchParticipant { TournamentPlayer = tp1, Score = 2, IsWinner = true },
                    new MatchParticipant { TournamentPlayer = tp3, Score = 1, IsWinner = false }
                }
            },
            new Match
            {
                Group = group,
                Status = MatchStatus.Completed,
                Participants =
                {
                    new MatchParticipant { TournamentPlayer = tp2, Score = 3, IsWinner = true },
                    new MatchParticipant { TournamentPlayer = tp3, Score = 2, IsWinner = false }
                }
            });
        await db.SaveChangesAsync();

        var groupStats = await service.GetGroupStatisticsAsync(tournament.Id, group.Id, owner.Id);
        Assert.NotNull(groupStats);
        Assert.Equal(p2.Id, groupStats.Standings[0].PlayerId);
        Assert.Equal(3, groupStats.Standings[0].LegsWon);
        Assert.Equal(p1.Id, groupStats.Standings[1].PlayerId);
        Assert.Equal(2, groupStats.Standings[1].LegsWon);

        var json = JsonConvert.SerializeObject(groupStats, new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver()
        });
        Assert.Contains("\"groupId\":", json);
        Assert.Contains("\"groupName\":\"Gruppe A\"", json);
        Assert.Contains("\"progressPercentage\":", json);
        Assert.Contains("\"standings\":[", json);
        Assert.Contains("\"isQualifiedForKnockout\":", json);
    }
}
