using DartForge.Shared.Enums;

namespace DartForge.Contracts.MatchMaker;

public class ManualGroupSetupDto
{
    public List<ManualGroupDto> Groups { get; set; } = new();
    public DateTimeOffset? StartTime { get; set; }
    public int? MatchDurationMinutes { get; set; }
    public int? BreakBetweenMatchesMinutes { get; set; }
    public KnockoutDrawMode KnockoutDrawMode { get; set; } = KnockoutDrawMode.Random;
}

public class ManualGroupDto
{
    public string Name { get; set; } = string.Empty;
    public int QualifiersCount { get; set; } = 1;
    public List<int> PlayerIds { get; set; } = new();
}
