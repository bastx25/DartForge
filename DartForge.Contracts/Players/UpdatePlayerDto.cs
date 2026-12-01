namespace DartForge.Contracts.Players;

public class UpdatePlayerDto
{
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public string? Nickname { get; set; }
}
