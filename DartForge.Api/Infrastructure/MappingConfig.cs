using DartForge.Contracts.Boards;
using DartForge.Contracts.Brackets;
using DartForge.Contracts.Groups;
using DartForge.Contracts.Locations;
using DartForge.Contracts.Matches;
using DartForge.Contracts.MatchParticipants;
using DartForge.Contracts.Players;
using DartForge.Contracts.Public;
using DartForge.Contracts.Statistics;
using DartForge.Contracts.TournamentPlayers;
using DartForge.Contracts.Tournaments;
using DartForge.EF.Models;
using DartForge.Shared.Enums;
using Mapster;

namespace DartForge.Api.Infrastructure;

public sealed class MappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Board, BoardDto>()
            .Map(dest => dest.LocationName, src => src.Location != null ? src.Location.Name : null);

        config.NewConfig<Board, PublicBoardDto>()
            .Map(dest => dest.LocationName, src => src.Location != null ? src.Location.Name : null);

        config.NewConfig<CreateBoardDto, Board>();
        config.NewConfig<UpdateBoardDto, Board>();

        config.NewConfig<Bracket, BracketDto>();
        config.NewConfig<CreateBracketDto, Bracket>();
        config.NewConfig<UpdateBracketDto, Bracket>();

        config.NewConfig<Group, GroupDto>()
            .Map(dest => dest.IsTiebreaker,
                src => src.IsTiebreaker || src.Name.Contains(MatchStatus.Tiebreaker.ToString(), StringComparison.OrdinalIgnoreCase))
            .Map(dest => dest.SourceGroupName,
                src => src.SourceGroup != null ? src.SourceGroup.Name : null);

        config.NewConfig<Location, LocationDto>();
        config.NewConfig<CreateLocationDto, Location>();
        config.NewConfig<UpdateLocationDto, Location>();

        config.NewConfig<MatchParticipant, MatchParticipantDto>()
            .Map(dest => dest.PlayerId,
                src => src.TournamentPlayer != null ? src.TournamentPlayer.PlayerId : 0)
            .Map(dest => dest.PlayerName,
                src => FormatPlayerName(src.TournamentPlayer != null ? src.TournamentPlayer.Player : null));

        config.NewConfig<CreateMatchParticipantDto, MatchParticipant>();
        config.NewConfig<UpdateMatchParticipantDto, MatchParticipant>();

        config.NewConfig<Match, MatchDto>()
            .Map(dest => dest.BoardLabel, src => src.Board != null ? src.Board.Label : null)
            .Map(dest => dest.Participants, src => src.Participants.OrderBy(p => p.Id).ToList());

        config.NewConfig<Match, BoardMatchDto>()
            .Map(dest => dest.MatchId, src => src.Id)
            .Map(dest => dest.BracketName, src => src.Bracket != null ? src.Bracket.Name : null)
            .Map(dest => dest.GroupName, src => src.Group != null ? src.Group.Name : null)
            .Map(dest => dest.TournamentName, src =>
                src.Bracket != null && src.Bracket.Tournament != null
                    ? src.Bracket.Tournament.Name
                    : src.Group != null && src.Group.Tournament != null
                        ? src.Group.Tournament.Name
                        : null)
            .Map(dest => dest.Participants, src => src.Participants.OrderBy(p => p.Id).ToList());

        config.NewConfig<TournamentPlayer, TournamentPlayerDto>();
        config.NewConfig<CreateTournamentPlayerDto, TournamentPlayer>();
        config.NewConfig<UpdateTournamentPlayerDto, TournamentPlayer>();

        config.NewConfig<CreateMatchDto, Match>();
        config.NewConfig<UpdateMatchDto, Match>();

        config.NewConfig<Player, PlayerDto>();
        config.NewConfig<CreatePlayerDto, Player>();
        config.NewConfig<UpdatePlayerDto, Player>();

        config.NewConfig<TournamentConfig, TournamentConfigDto>();
        config.NewConfig<CreateTournamentConfigDto, TournamentConfig>();
        config.NewConfig<UpdateTournamentConfigDto, TournamentConfig>();

        config.NewConfig<Tournament, TournamentDto>()
            .Map(dest => dest.LocationId, src => src.Locationid)
            .Map(dest => dest.Config,
                src => src.Configurations.OrderByDescending(c => c.VersionNr).FirstOrDefault());

        config.NewConfig<Tournament, TournamentDetailDto>()
            .Map(dest => dest.LocationId, src => src.Locationid)
            .Map(dest => dest.LocationName, src => src.Location != null ? src.Location.Name : null)
            .Map(dest => dest.PlayerCount, src => src.TournamentPlayers.Count)
            .Map(dest => dest.Config,
                src => src.Configurations.OrderByDescending(c => c.VersionNr).FirstOrDefault())
            .Map(dest => dest.Configurations,
                src => src.Configurations.OrderByDescending(c => c.VersionNr).ToList())
            .Map(dest => dest.Groups,
                src => src.Groups.OrderBy(g => g.Sequence).ToList())
            .Map(dest => dest.Brackets,
                src => src.Brackets.OrderByDescending(b => b.Sequence).ToList());

        config.NewConfig<CreateTournamentDto, Tournament>()
            .Map(dest => dest.Locationid, src => src.LocationId)
            .Ignore(dest => dest.Configurations);

        config.NewConfig<UpdateTournamentDto, Tournament>()
            .Map(dest => dest.Locationid, src => src.LocationId)
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.OwnerId)
            .Ignore(dest => dest.Code)
            .Ignore(dest => dest.Owner)
            .Ignore(dest => dest.Location)
            .Ignore(dest => dest.TournamentPlayers)
            .Ignore(dest => dest.Groups)
            .Ignore(dest => dest.Brackets)
            .Ignore(dest => dest.Configurations);

        config.NewConfig<Tournament, PublicTournamentDto>()
            .Map(dest => dest.Config,
                src => src.Configurations.OrderByDescending(c => c.VersionNr).FirstOrDefault())
            .Map(dest => dest.Groups,
                src => src.Groups.OrderBy(g => g.Sequence).ToList())
            .Map(dest => dest.Brackets,
                src => src.Brackets.OrderByDescending(b => b.Sequence).ToList());

        config.NewConfig<Group, StatisticsGroupOptionDto>()
            .Map(dest => dest.IsTiebreaker,
                src => src.IsTiebreaker || src.Name.Contains(MatchStatus.Tiebreaker.ToString(), StringComparison.OrdinalIgnoreCase))
            .Map(dest => dest.SourceGroupName,
                src => src.SourceGroup != null ? src.SourceGroup.Name : null);

        config.NewConfig<Bracket, StatisticsBracketOptionDto>()
            .Map(dest => dest.Name,
                src => !string.IsNullOrWhiteSpace(src.Name) ? src.Name : $"Runde {src.Sequence}");

        config.NewConfig<Tournament, StatisticsOverviewDto>()
            .Map(dest => dest.TournamentId, src => src.Id)
            .Map(dest => dest.TournamentName, src => src.Name)
            .Map(dest => dest.TournamentStatus, src => src.Status)
            .Map(dest => dest.Mode,
                src => src.Configurations
                    .OrderByDescending(c => c.VersionNr)
                    .Select(c => (TournamentMode?)c.Mode)
                    .FirstOrDefault())
            .Map(dest => dest.TotalPlayers, src => src.TournamentPlayers.Count)
            .Map(dest => dest.QualifiedPlayers, src => src.TournamentPlayers.Count(tp => tp.IsQualifiedForKnockout))
            .Map(dest => dest.TotalGroups, src => src.Groups.Count)
            .Map(dest => dest.TiebreakerGroups,
                src => src.Groups.Count(g => g.IsTiebreaker || g.Name.Contains(MatchStatus.Tiebreaker.ToString(), StringComparison.OrdinalIgnoreCase)))
            .Map(dest => dest.TotalBrackets, src => src.Brackets.Count);
    }

    private static string FormatPlayerName(Player? player)
    {
        if (player is null)
        {
            return string.Empty;
        }

        if (!string.IsNullOrWhiteSpace(player.Nickname))
        {
            return player.DisplayName;
        }

        return $"{player.FirstName} {player.LastName}".Trim();
    }
}
