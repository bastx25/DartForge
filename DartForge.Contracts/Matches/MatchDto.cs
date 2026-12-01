using DartForge.Contracts.MatchParticipants;
using DartForge.Shared.Enums;

namespace DartForge.Contracts.Matches;

public class MatchDto
{
    public int Id { get; set; }
    public int? BoardId { get; set; }
    public string? BoardLabel { get; set; }
    public int? BracketId { get; set; }
    public int? GroupId { get; set; }
    public MatchStatus Status { get; set; }
    public DateTimeOffset? PlannedStart { get; set; }
    public DateTimeOffset? PlannedEnd { get; set; }
    public DateTimeOffset? ActualStart { get; set; }
    public DateTimeOffset? ActualEnd { get; set; }
    public List<MatchParticipantDto> Participants { get; set; } = new();
}
