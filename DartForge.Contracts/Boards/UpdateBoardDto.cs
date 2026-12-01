namespace DartForge.Contracts.Boards;

public class UpdateBoardDto
{
    public int LocationId { get; set; }
    public string? Label { get; set; }
    public bool IsActive { get; set; }
}
