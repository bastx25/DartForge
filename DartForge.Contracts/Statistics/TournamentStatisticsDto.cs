namespace DartForge.Contracts.Statistics;

public class TournamentStatisticsDto
{
    public StatisticsOverviewDto Overview { get; set; } = new();
    public List<PlayerStatisticsDto> MostWinsPlayers { get; set; } = new();
    public List<PlayerStatisticsDto> MostLossesPlayers { get; set; } = new();
    public List<PlayerStatisticsDto> Players { get; set; } = new();
    public ResultStatisticsDto Results { get; set; } = new();
    public List<StatisticsGroupOptionDto> Groups { get; set; } = new();
    public List<StatisticsBracketOptionDto> Brackets { get; set; } = new();
}
