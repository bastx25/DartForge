using DartForge.Shared.Enums;

namespace DartForge.Contracts.Statistics;

public class StatisticsGroupOptionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Sequence { get; set; }
    public int QualifiersPerGroup { get; set; }
    public bool IsTiebreaker { get; set; }
    public int? SourceGroupId { get; set; }
    public string? SourceGroupName { get; set; }
}

public class StatisticsBracketOptionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Sequence { get; set; }
    public BracketStatus Status { get; set; }
    public DateTimeOffset PlannedStart { get; set; }
    public DateTimeOffset? PlannedEnd { get; set; }
}
