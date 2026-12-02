using System.ComponentModel.DataAnnotations.Schema;

namespace DartForge.EF.Models
{
    [Table("Groups")]
    public class Group
    {
        public int Id { get; set; }
        public int TournamentId { get; set; }
        public int Sequence { get; set; }
        public string Name { get; set; } = string.Empty;
        public int QualifiersPerGroup { get; set; }
        public bool IsTiebreaker { get; set; }
        public int? SourceGroupId { get; set; }

        // Navigation
        public Tournament Tournament { get; set; } = null!;
        public Group? SourceGroup { get; set; }
        public ICollection<Group> TiebreakerGroups { get; set; } = new List<Group>();
        public ICollection<TournamentPlayer> TournamentPlayers { get; set; } = new List<TournamentPlayer>();
        public ICollection<Match> Matches { get; set; } = new List<Match>();
    }
}
