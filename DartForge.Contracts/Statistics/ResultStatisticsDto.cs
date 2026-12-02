namespace DartForge.Contracts.Statistics;

public class ResultStatisticsDto
{
    public int CompletedMatches { get; set; }
    public int TotalWins { get; set; }
    public int TotalLosses { get; set; }
    public double? WinLossRatio { get; set; }
    public int TotalLegsPlayed { get; set; }
    public double AverageLegsPerMatch { get; set; }
    public int? HighestWinningScore { get; set; }
    public int? HighestTotalLegsInMatch { get; set; }
    public int CleanSweeps { get; set; }
    public int CloseMatches { get; set; }
    public double? AverageMatchDurationMinutes { get; set; }
    public List<ScoreDistributionDto> ScoreDistributions { get; set; } = new();
}

public class ScoreDistributionDto
{
    public string ScoreLabel { get; set; } = string.Empty;
    public int WinnerScore { get; set; }
    public int LoserScore { get; set; }
    public int Count { get; set; }
    public double Percentage { get; set; }
}
