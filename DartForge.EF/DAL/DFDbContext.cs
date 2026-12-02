using DartForge.EF.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DartForge.EF.DAL
{
    public class DFDbContext : IdentityDbContext<ApplicationUser>
    {
        public DFDbContext(DbContextOptions<DFDbContext> dbContextOptions) : base(dbContextOptions)
        {
        }

        public virtual DbSet<ApplicationUser> ApplicationUsers { get; set; }
        public virtual DbSet<Availability> Availabilities { get; set; }
        public virtual DbSet<Board> Boards { get; set; }
        public virtual DbSet<Bracket> Brackets { get; set; }
        public virtual DbSet<Group> Groups { get; set; }
        public virtual DbSet<Location> Locations { get; set; }
        public virtual DbSet<Match> Matches { get; set; }
        public virtual DbSet<MatchParticipant> MatchParticipants { get; set; }
        public virtual DbSet<Player> Players { get; set; }
        public virtual DbSet<RefreshToken> RefreshTokens { get; set; }
        public virtual DbSet<Tournament> Tournaments { get; set; }
        public virtual DbSet<TournamentConfig> TournamentConfigs { get; set; }
        public virtual DbSet<TournamentPlayer> TournamentPlayers { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<RefreshToken>(entity =>
            {
                entity.HasOne(r => r.Owner)
                    .WithMany(u => u.RefreshTokens)
                    .HasForeignKey(r => r.OwnerId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(r => r.Token).IsUnique();
                entity.HasIndex(r => r.OwnerId);
            });

            builder.Entity<Location>(entity =>
            {
                entity.HasOne(l => l.Owner)
                    .WithMany(u => u.Locations)
                    .HasForeignKey(l => l.OwnerId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(l => l.OwnerId);
            });

            builder.Entity<Board>(entity =>
            {
                entity.HasOne(b => b.Owner)
                    .WithMany(u => u.Boards)
                    .HasForeignKey(b => b.OwnerId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(b => b.Location)
                    .WithMany(l => l.Boards)
                    .HasForeignKey(b => b.LocationId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(b => b.OwnerId);
                entity.HasIndex(b => b.LocationId);
            });

            builder.Entity<Player>(entity =>
            {
                entity.HasOne(p => p.Owner)
                    .WithMany(u => u.Players)
                    .HasForeignKey(p => p.OwnerId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(p => p.OwnerId);
            });

            builder.Entity<Tournament>(entity =>
            {
                entity.HasOne(t => t.Owner)
                    .WithMany(u => u.Tournaments)
                    .HasForeignKey(t => t.OwnerId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(t => t.Location)
                    .WithMany(l => l.Tournaments)
                    .HasForeignKey(t => t.Locationid)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(t => t.Code).IsUnique();
                entity.HasIndex(t => t.OwnerId);
            });

            builder.Entity<TournamentConfig>(entity =>
            {
                entity.HasOne(tc => tc.Tournament)
                    .WithMany(t => t.Configurations)
                    .HasForeignKey(tc => tc.TournamentId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(tc => new { tc.TournamentId, tc.VersionNr }).IsUnique();
            });

            builder.Entity<Group>(entity =>
            {
                entity.HasOne(g => g.Tournament)
                    .WithMany(t => t.Groups)
                    .HasForeignKey(g => g.TournamentId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(g => g.SourceGroup)
                    .WithMany(g => g.TiebreakerGroups)
                    .HasForeignKey(g => g.SourceGroupId)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasIndex(g => new { g.TournamentId, g.Sequence });
                entity.HasIndex(g => g.SourceGroupId);
            });

            builder.Entity<Bracket>(entity =>
            {
                entity.HasOne(b => b.Tournament)
                    .WithMany(t => t.Brackets)
                    .HasForeignKey(b => b.TournamentId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(b => new { b.TournamentId, b.Sequence });
            });

            builder.Entity<TournamentPlayer>(entity =>
            {
                entity.HasOne(tp => tp.Tournament)
                    .WithMany(t => t.TournamentPlayers)
                    .HasForeignKey(tp => tp.TournamentId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(tp => tp.Player)
                    .WithMany(p => p.TournamentPlayers)
                    .HasForeignKey(tp => tp.PlayerId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(tp => tp.Group)
                    .WithMany(g => g.TournamentPlayers)
                    .HasForeignKey(tp => tp.GroupId)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasIndex(tp => new { tp.TournamentId, tp.PlayerId }).IsUnique();
                entity.HasIndex(tp => tp.GroupId);
            });

            builder.Entity<Availability>(entity =>
            {
                entity.HasOne(a => a.TournamentPlayer)
                    .WithMany(tp => tp.Availabilities)
                    .HasForeignKey(a => a.TournamentPlayerId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<Match>(entity =>
            {
                entity.HasOne(m => m.Board)
                    .WithMany(b => b.Matches)
                    .HasForeignKey(m => m.BoardId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(m => m.Bracket)
                    .WithMany(b => b.Matches)
                    .HasForeignKey(m => m.BracketId)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(m => m.Group)
                    .WithMany(g => g.Matches)
                    .HasForeignKey(m => m.GroupId)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasIndex(m => m.BoardId);
                entity.HasIndex(m => m.BracketId);
                entity.HasIndex(m => m.GroupId);
            });

            builder.Entity<MatchParticipant>(entity =>
            {
                entity.HasOne(mp => mp.Match)
                    .WithMany(m => m.Participants)
                    .HasForeignKey(mp => mp.MatchId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(mp => mp.TournamentPlayer)
                    .WithMany(tp => tp.MatchParticipants)
                    .HasForeignKey(mp => mp.TournamentPlayerId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(mp => new { mp.MatchId, mp.TournamentPlayerId }).IsUnique();
            });
        }
    }
}
