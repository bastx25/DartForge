using DartForge.Shared.Enums;

namespace DartForge.Contracts.Statistics;

public class StatisticsOverviewDto
{
    public int TournamentId { get; set; }
    public string TournamentName { get; set; } = string.Empty;
    public TournamentStatus TournamentStatus { get; set; }
    public TournamentMode? Mode { get; set; }
    public DateTimeOffset StartDate { get; set; }

    public int TotalPlayers { get; set; }
    public int QualifiedPlayers { get; set; }
    public int TotalGroups { get; set; }
    public int TiebreakerGroups { get; set; }
    public int TotalBrackets { get; set; }

    public int TotalMatches { get; set; }
    public int CompletedMatches { get; set; }
    public int OpenMatches { get; set; }
    public int NotStartedMatches { get; set; }
    public int InProgressMatches { get; set; }
    public int CancelledMatches { get; set; }
    public int ByeMatches { get; set; }
    public int MatchesWithoutBoard { get; set; }

    public int GroupMatchesTotal { get; set; }
    public int GroupMatchesCompleted { get; set; }
    public int BracketMatchesTotal { get; set; }
    public int BracketMatchesCompleted { get; set; }

    public double ProgressPercentage { get; set; }
}
