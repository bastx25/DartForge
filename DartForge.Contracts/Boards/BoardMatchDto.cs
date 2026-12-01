using DartForge.Contracts.MatchParticipants;
using DartForge.Shared.Enums;

namespace DartForge.Contracts.Boards;

public class BoardMatchDto
{
    public int MatchId { get; set; }
    public DateTimeOffset? PlannedStart { get; set; }
    public DateTimeOffset? ActualStart { get; set; }
    public MatchStatus Status { get; set; }
    public List<MatchParticipantDto> Participants { get; set; } = new();
}
