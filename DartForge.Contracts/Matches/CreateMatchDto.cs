using DartForge.Shared.Enums;

namespace DartForge.Contracts.Matches;

public class CreateMatchDto
{
    public int? BoardId { get; set; }
    public int? BracketId { get; set; }
    public int? GroupId { get; set; }
    public MatchStatus Status { get; set; } = MatchStatus.Scheduled;
    public DateTimeOffset? PlannedStart { get; set; }
    public DateTimeOffset? PlannedEnd { get; set; }
}
