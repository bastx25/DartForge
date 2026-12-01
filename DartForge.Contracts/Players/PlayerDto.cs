namespace DartForge.Contracts.Players;

public class PlayerDto
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public string? Nickname { get; set; }
}
