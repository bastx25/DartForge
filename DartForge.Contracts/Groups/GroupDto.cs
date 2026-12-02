namespace DartForge.Contracts.Groups;

public class GroupDto
{
    public int Id { get; set; }
    public int TournamentId { get; set; }
    public int Sequence { get; set; }
    public string Name { get; set; } = string.Empty;
    public int QualifiersPerGroup { get; set; }
    public bool IsTiebreaker { get; set; }
    public int? SourceGroupId { get; set; }
    public string? SourceGroupName { get; set; }
}
