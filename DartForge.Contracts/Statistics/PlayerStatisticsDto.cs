namespace DartForge.Contracts.Statistics;

public class PlayerStatisticsDto
{
    public int TournamentPlayerId { get; set; }
    public int PlayerId { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public string? Nickname { get; set; }
    public int? GroupId { get; set; }
    public string? GroupName { get; set; }
    public bool IsQualifiedForKnockout { get; set; }

    public int MatchesPlayed { get; set; }
    public int OpenMatches { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public int Byes { get; set; }
    public double WinRate { get; set; }

    public int LegsWon { get; set; }
    public int LegsLost { get; set; }
    public int LegDifference { get; set; }
    public double AverageLegsWonPerMatch { get; set; }
}
