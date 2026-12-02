using System.Security.Claims;
using DartForge.Api.Controllers;
using DartForge.Api.Interfaces;
using DartForge.Contracts.Statistics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace DartForge.Tests;

public class TournamentStatisticsControllerTests
{
    private sealed class StubStatisticsService : ITournamentStatisticsService
    {
        public TournamentStatisticsDto? OverallResult { get; set; }
        public GroupStatisticsDto? GroupResult { get; set; }
        public BracketStatisticsDto? BracketResult { get; set; }

        public Task<TournamentStatisticsDto?> GetTournamentStatisticsAsync(
            int tournamentId,
            string ownerId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(OverallResult);

        public Task<GroupStatisticsDto?> GetGroupStatisticsAsync(
            int tournamentId,
            int groupId,
            string ownerId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(GroupResult);

        public Task<BracketStatisticsDto?> GetBracketStatisticsAsync(
            int tournamentId,
            int bracketId,
            string ownerId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(BracketResult);
    }

    private static TournamentStatisticsController CreateController(
        ITournamentStatisticsService service,
        string? userId = "owner-1")
    {
        var controller = new TournamentStatisticsController(service);
        var identity = userId is not null
            ? new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, userId) }, "Bearer")
            : new ClaimsIdentity();

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(identity)
            }
        };
        return controller;
    }

    [Fact]
    public void Controller_RequiresAuthorizationAndIsNotAnonymous()
    {
        var controllerType = typeof(TournamentStatisticsController);
        Assert.NotEmpty(controllerType.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true));
        Assert.Empty(controllerType.GetCustomAttributes(typeof(AllowAnonymousAttribute), inherit: true));

        foreach (var method in controllerType.GetMethods().Where(m => m.DeclaringType == controllerType))
        {
            Assert.Empty(method.GetCustomAttributes(typeof(AllowAnonymousAttribute), inherit: true));
        }
    }

    [Fact]
    public async Task Endpoints_ReturnNotFound_WhenServiceDeniesAccessOrResourceMissing()
    {
        var controller = CreateController(new StubStatisticsService());

        var overall = await controller.GetTournamentStatistics(1);
        var group = await controller.GetGroupStatistics(1, 2);
        var bracket = await controller.GetBracketStatistics(1, 3);

        Assert.IsType<NotFoundObjectResult>(overall.Result);
        Assert.IsType<NotFoundObjectResult>(group.Result);
        Assert.IsType<NotFoundObjectResult>(bracket.Result);
    }

    [Fact]
    public async Task Endpoints_ReturnOk_WhenAuthorizedDataExists()
    {
        var stub = new StubStatisticsService
        {
            OverallResult = new TournamentStatisticsDto(),
            GroupResult = new GroupStatisticsDto { GroupId = 2, TournamentId = 1, GroupName = "Gruppe A" },
            BracketResult = new BracketStatisticsDto { BracketId = 3, TournamentId = 1, BracketName = "Finale" }
        };
        var controller = CreateController(stub);

        var overall = await controller.GetTournamentStatistics(1);
        var group = await controller.GetGroupStatistics(1, 2);
        var bracket = await controller.GetBracketStatistics(1, 3);

        Assert.IsType<OkObjectResult>(overall.Result);
        Assert.IsType<OkObjectResult>(group.Result);
        Assert.IsType<OkObjectResult>(bracket.Result);
    }

    [Fact]
    public async Task Endpoints_ThrowUnauthorized_WhenNameIdentifierClaimMissing()
    {
        var controller = CreateController(new StubStatisticsService(), userId: null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => controller.GetTournamentStatistics(1));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => controller.GetGroupStatistics(1, 2));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => controller.GetBracketStatistics(1, 3));
    }
}
