using DartForge.Shared.Enums;

namespace DartForge.Contracts.Tournaments;

public class TournamentConfigDto
{
    public int Id { get; set; }
    public int TournamentId { get; set; }
    public int VersionNr { get; set; }
    public TournamentMode Mode { get; set; }
    public int MatchDurationMinutes { get; set; }
    public int BreakBetweenMatchesMinutes { get; set; }
    public int GroupCount { get; set; }
    public int? PlayersPerGroup { get; set; }
    public int QualifiersPerGroup { get; set; }
    public KnockoutDrawMode KnockoutDrawMode { get; set; }
}

public class CreateTournamentConfigDto
{
    public TournamentMode Mode { get; set; } = TournamentMode.GroupStage;
    public int MatchDurationMinutes { get; set; } = 30;
    public int BreakBetweenMatchesMinutes { get; set; } = 5;
    public int GroupCount { get; set; } = 1;
    public int? PlayersPerGroup { get; set; }
    public int QualifiersPerGroup { get; set; } = 1;
    public KnockoutDrawMode KnockoutDrawMode { get; set; } = KnockoutDrawMode.Random;
}

public class UpdateTournamentConfigDto : CreateTournamentConfigDto
{
}
