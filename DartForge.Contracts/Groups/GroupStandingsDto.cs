namespace DartForge.Contracts.Groups;

public class GroupStandingsDto
{
    public int GroupId { get; set; }
    public int TournamentId { get; set; }
    public string GroupName { get; set; } = string.Empty;
    public int Sequence { get; set; }
    public int QualifiersPerGroup { get; set; }
    public bool IsTiebreaker { get; set; }
    public int? SourceGroupId { get; set; }
    public string? SourceGroupName { get; set; }

    public int TotalMatches { get; set; }
    public int CompletedMatches { get; set; }
    public int OpenMatches { get; set; }
    public bool HasOpenRegularMatches { get; set; }
    public bool TiebreakerRequired { get; set; }
    public bool HasPendingTiebreaker { get; set; }
    public string? TiebreakerStatusLabel { get; set; }
    public List<int> TiebreakerGroupIds { get; set; } = new();

    public List<GroupStandingEntryDto> Standings { get; set; } = new();
}

public class GroupStandingEntryDto
{
    public int Rank { get; set; }
    public int TournamentPlayerId { get; set; }
    public int PlayerId { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public string? Nickname { get; set; }
    public int MatchesPlayed { get; set; }
    public int OpenMatches { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public double WinRate { get; set; }
    public int LegsWon { get; set; }
    public int LegsLost { get; set; }
    public int LegDifference { get; set; }
    public bool IsQualifiedForKnockout { get; set; }
    public bool IsTiedAtCutoff { get; set; }
    public bool ResolvedViaTiebreaker { get; set; }
}
