using DartForge.Contracts.Groups;
using DartForge.Contracts.Players;

namespace DartForge.Contracts.TournamentPlayers;

public class TournamentPlayerDto
{
    public int Id { get; set; }
    public int TournamentId { get; set; }
    public int PlayerId { get; set; }
    public int? GroupId { get; set; }
    public bool IsQualifiedForKnockout { get; set; }
    public PlayerDto? Player { get; set; }
    public GroupDto? Group { get; set; }
}

public class CreateTournamentPlayerDto
{
    public int TournamentId { get; set; }
    public int PlayerId { get; set; }
    public int? GroupId { get; set; }
    public bool IsQualifiedForKnockout { get; set; }
}

public class UpdateTournamentPlayerDto
{
    public int? GroupId { get; set; }
    public bool IsQualifiedForKnockout { get; set; }
}

public class BulkUpdateTournamentPlayerDto
{
    public int Id { get; set; }
    public int? GroupId { get; set; }
    public bool IsQualifiedForKnockout { get; set; }
}
