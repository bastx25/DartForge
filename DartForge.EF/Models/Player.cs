using System.ComponentModel.DataAnnotations.Schema;

namespace DartForge.EF.Models
{
    [Table("Players")]
    public class Player
    {
        public int Id { get; set; }
        public string OwnerId { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string? LastName { get; set; }
        public string? Nickname { get; set; }

        [NotMapped]
        public string DisplayName
        {
            get
            {
                if(!string.IsNullOrWhiteSpace(Nickname))
                {
                    return FirstName + $" '{Nickname}' " + LastName;
                }
                
                return FirstName + " " + LastName;
            }
        }
            

        //Navigation
        public ApplicationUser Owner { get; set; } = null!;
        public ICollection<TournamentPlayer> TournamentPlayers { get; set; } = new List<TournamentPlayer>();
    }
}
