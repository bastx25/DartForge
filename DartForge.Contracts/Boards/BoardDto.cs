namespace DartForge.Contracts.Boards;

public class BoardDto
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public int LocationId { get; set; }
    public string? LocationName { get; set; }
    public string? Label { get; set; }
    public bool IsActive { get; set; }
}
