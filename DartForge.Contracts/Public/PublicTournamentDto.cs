using DartForge.Contracts.Brackets;
using DartForge.Contracts.Groups;
using DartForge.Contracts.Tournaments;
using DartForge.Shared.Enums;

namespace DartForge.Contracts.Public;

public class PublicTournamentDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TournamentStatus Status { get; set; }
    public DateTimeOffset StartDate { get; set; }
    public int TotalMatches { get; set; }
    public TournamentConfigDto? Config { get; set; }
    public List<GroupDto> Groups { get; set; } = new();
    public List<BracketDto> Brackets { get; set; } = new();
}
