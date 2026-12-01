using DartForge.Contracts.MatchParticipants;
using DartForge.Shared.Enums;

namespace DartForge.Contracts.Boards;

public class BoardMatchDto
{
    public int MatchId { get; set; }
    public int? BracketId { get; set; }
    public string? BracketName { get; set; }
    public int? GroupId { get; set; }
    public string? GroupName { get; set; }
    public string? TournamentName { get; set; }
    public DateTimeOffset? PlannedStart { get; set; }
    public DateTimeOffset? ActualStart { get; set; }
    public MatchStatus Status { get; set; }
    public List<MatchParticipantDto> Participants { get; set; } = new();
}
