namespace DartForge.Contracts.Boards;

public class FinishBoardMatchDto
{
    public List<FinishBoardMatchParticipantDto> Participants { get; set; } = new();
}

public class FinishBoardMatchParticipantDto
{
    public int ParticipantId { get; set; }
    public int Score { get; set; }
}
