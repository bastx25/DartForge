using DartForge.Shared.Enums;

namespace DartForge.Contracts.Matches;

public class UpdateMatchDto
{
    public int? BoardId { get; set; }
    public int? BracketId { get; set; }
    public int? GroupId { get; set; }
    public MatchStatus Status { get; set; }
    public DateTimeOffset? PlannedStart { get; set; }
    public DateTimeOffset? PlannedEnd { get; set; }
    public DateTimeOffset? ActualStart { get; set; }
    public DateTimeOffset? ActualEnd { get; set; }
}
