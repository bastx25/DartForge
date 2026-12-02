using DartForge.Shared.Enums;

namespace DartForge.Contracts.Statistics;

public class BracketStatisticsDto
{
    public int BracketId { get; set; }
    public int TournamentId { get; set; }
    public string TournamentName { get; set; } = string.Empty;
    public string BracketName { get; set; } = string.Empty;
    public int Sequence { get; set; }
    public BracketStatus Status { get; set; }
    public DateTimeOffset PlannedStart { get; set; }
    public DateTimeOffset? PlannedEnd { get; set; }

    public int ParticipantCount { get; set; }
    public int ExpectedSlots { get; set; }
    public int OpenParticipantSlots { get; set; }

    public int TotalMatches { get; set; }
    public int TotalEncounters { get; set; }
    public int CompletedMatches { get; set; }
    public int OpenMatches { get; set; }
    public int NotStartedMatches { get; set; }
    public int InProgressMatches { get; set; }
    public int CancelledMatches { get; set; }
    public int ByeMatches { get; set; }
    public int MatchesWithoutBoard { get; set; }
    public int WaitingForOpponentsMatches { get; set; }
    public int ReadyToPlayMatches { get; set; }

    public int DecidedEncounters { get; set; }
    public int PendingEncounters { get; set; }
    public double ProgressPercentage { get; set; }

    public bool IsFinalBracket { get; set; }
    public bool HasNextBracket { get; set; }
    public string? NextBracketName { get; set; }
    public int AdvancingWinnersCount { get; set; }
    public int AdvancedToNextBracketCount { get; set; }

    public PlayerStatisticsDto? Winner { get; set; }
    public List<PlayerStatisticsDto> TopWinners { get; set; } = new();
    public List<PlayerStatisticsDto> Players { get; set; } = new();
}
