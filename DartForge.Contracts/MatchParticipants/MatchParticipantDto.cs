namespace DartForge.Contracts.MatchParticipants;

public class MatchParticipantDto
{
    public int Id { get; set; }
    public int MatchId { get; set; }
    public int TournamentPlayerId { get; set; }
    public int PlayerId { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public int Score { get; set; }
    public bool IsWinner { get; set; }
}
