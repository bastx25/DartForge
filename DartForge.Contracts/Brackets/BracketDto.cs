using DartForge.Shared.Enums;

namespace DartForge.Contracts.Brackets;

public class BracketDto
{
    public int Id { get; set; }
    public int TournamentId { get; set; }
    public int Sequence { get; set; }
    public string? Name { get; set; }
    public DateTimeOffset PlannedStart { get; set; }
    public DateTimeOffset? PlannedEnd { get; set; }
    public BracketStatus Status { get; set; }
}
