using DartForge.Shared.Enums;

namespace DartForge.Contracts.MatchMaker;

public class GenerateGroupsDto
{
    public int GroupCount { get; set; } = 1;
    public int QualifiersPerGroup { get; set; } = 1;
    public int? PlayersPerGroup { get; set; }
    public DateTimeOffset? StartTime { get; set; }
    public int? MatchDurationMinutes { get; set; }
    public int? BreakBetweenMatchesMinutes { get; set; }
    public KnockoutDrawMode KnockoutDrawMode { get; set; } = KnockoutDrawMode.Random;
    public List<int>? PlayerIds { get; set; }
}
