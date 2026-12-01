using DartForge.Contracts.Brackets;
using DartForge.Contracts.Groups;
using DartForge.Shared.Enums;

namespace DartForge.Contracts.Tournaments;

public class TournamentDto
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public int LocationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TournamentStatus Status { get; set; }
    public DateTimeOffset StartDate { get; set; }
    public TournamentConfigDto? Config { get; set; }
}

public class TournamentDetailDto : TournamentDto
{
    public string? LocationName { get; set; }
    public int PlayerCount { get; set; }
    public List<TournamentConfigDto> Configurations { get; set; } = new();
    public List<GroupDto> Groups { get; set; } = new();
    public List<BracketDto> Brackets { get; set; } = new();
}

public class CreateTournamentDto
{
    public int LocationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TournamentStatus Status { get; set; } = TournamentStatus.Draft;
    public DateTimeOffset StartDate { get; set; }
    public CreateTournamentConfigDto? Config { get; set; }
}

public class UpdateTournamentDto
{
    public int LocationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TournamentStatus Status { get; set; }
    public DateTimeOffset StartDate { get; set; }
}
