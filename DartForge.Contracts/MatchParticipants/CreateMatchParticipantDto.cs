namespace DartForge.Contracts.MatchParticipants;

public class CreateMatchParticipantDto
{
    public int MatchId { get; set; }
    public int TournamentPlayerId { get; set; }
    public int Score { get; set; }
    public bool IsWinner { get; set; }
}
