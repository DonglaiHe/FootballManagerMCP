using FootballManager.Api.Responses.Competitions;
using FootballManager.Domain.Competitions;
using FootballManager.Domain.Players;
using FootballManager.Domain.Tactics;
using FootballManager.Infrastructure.Clients;
using FootballManager.Infrastructure.Dtos;
using FootballManager.Infrastructure.Dtos.Competitions;
using FootballManager.Infrastructure.Dtos.Scouting;
using FootballManager.Infrastructure.Mappings;
using Mapster;

namespace FootballManager.Tests;

public class CompetitionMappingTests
{
    private readonly TypeAdapterConfig _config = new();

    public CompetitionMappingTests()
    {
        new MappingConfig().Register(_config);
    }

    [Fact]
    public void A_stat_row_reads_with_every_position_the_player_can_play()
    {
        var row = new BridgeStatRowDto
        {
            PlayerId = 2000199529,
            Name = "Cameron Gauci",
            Age = 26,
            Positions = 4680,
            Minutes = 2491,
            TeamId = 74010202,
            Team = "Llantwit Major",
            Value = 12.926342964172363,
            Rank = "1ère"
        }.Adapt<CompetitionStatRow>(_config);

        Assert.Equal([PitchPosition.DL, PitchPosition.WBL, PitchPosition.ML, PitchPosition.AML], row.Positions);
        Assert.Equal(12.93, row.Value);
        Assert.Equal("Llantwit Major", row.Team);
    }

    [Fact]
    public void Tied_players_share_the_rank_above_them()
    {
        var ranks = CompetitionsBridgeClient.Ranks(["1ère", "2e", "=", "4e", "=", "=", "7e"]);

        Assert.Equal([1, 2, 2, 4, 4, 4, 7], ranks);
    }

    [Fact]
    public void A_first_row_without_a_number_still_ranks_first()
    {
        Assert.Equal([1, 1], CompetitionsBridgeClient.Ranks(["=", null]));
    }

    [Fact]
    public void An_amateur_contract_has_no_end_date_wage_or_asking_price()
    {
        var contract = new BridgePlayerContractDto
        {
            EndDate = "1900-01-02",
            HasEndDate = false,
            Type = new BridgeSortedValueDto { DisplayValue = "Mensuel", SortValue = 1 },
            Status = new BridgeSortedValueDto { DisplayValue = "Contrat amateur", SortValue = 4 },
            Wage = new BridgeOptionDto { DisplayValue = "N/A", PropertyValue = 0 },
            Value = new BridgeTransferValueDto { AskingPrice = -1, TransferValueRangeString = "0 €" },
            TransferStatus = new BridgeTransferStatusDto { TransferStatusDescription = new BridgeTransferStatusTextDto { Text = "Non déf." } }
        }.Adapt<PlayerContract>(_config);

        Assert.Equal("Contrat amateur", contract.Status);
        Assert.Equal("Mensuel", contract.Type);
        Assert.Null(contract.EndDate);
        Assert.Null(contract.Wage);
        Assert.Null(contract.AskingPrice);
        Assert.Equal("0 €", contract.Value);
        Assert.Equal("Non déf.", contract.TransferStatus);
    }

    [Fact]
    public void A_part_time_contract_keeps_its_end_date_wage_and_asking_price()
    {
        var contract = new BridgePlayerContractDto
        {
            EndDate = "2027-05-31",
            HasEndDate = true,
            Status = new BridgeSortedValueDto { DisplayValue = "Contrat à mi-temps", SortValue = 6 },
            Wage = new BridgeOptionDto { DisplayValue = "180 € - 290 € p/m", PropertyValue = 180 },
            Value = new BridgeTransferValueDto { AskingPrice = 5000, TransferValueRangeString = "4K € - 6K €" }
        }.Adapt<PlayerContract>(_config);

        Assert.Equal("2027-05-31", contract.EndDate);
        Assert.Equal("180 € - 290 € p/m", contract.Wage);
        Assert.Equal(5000, contract.AskingPrice);
        Assert.Null(contract.TransferStatus);
    }

    [Fact]
    public void A_squad_player_reads_with_his_positions_and_his_contract()
    {
        var player = new BridgeContractedPlayerDto
        {
            Id = 2000199529,
            Name = "Cameron Gauci",
            Age = 26,
            Positions = 4680,
            EndDate = "2030-06-30",
            HasEndDate = true,
            Status = new BridgeSortedValueDto { DisplayValue = "Contrat à mi-temps", SortValue = 6 },
            Wage = new BridgeOptionDto { DisplayValue = "180 € p/m", PropertyValue = 180 }
        }.Adapt<ContractedPlayer>(_config);

        Assert.Equal((2000199529, "Cameron Gauci", 26), (player.Id, player.Name, player.Age));
        Assert.Equal([PitchPosition.DL, PitchPosition.WBL, PitchPosition.ML, PitchPosition.AML], player.Positions);
        Assert.Equal("2030-06-30", player.Contract.EndDate);
        Assert.Equal("Contrat à mi-temps", player.Contract.Status);
        Assert.Equal("180 € p/m", player.Contract.Wage);
    }

    [Fact]
    public void A_squad_player_on_amateur_terms_has_no_end_date()
    {
        var player = new BridgeContractedPlayerDto { Id = 1, Name = "Amateur", EndDate = "1900-01-02", HasEndDate = false }
            .Adapt<ContractedPlayer>(_config);

        Assert.Null(player.Contract.EndDate);
        Assert.Empty(player.Positions);
    }

    [Fact]
    public void A_league_reads_with_its_nation_and_reputation()
    {
        var league = new BridgeCompetitionDto { Id = 29236869, Name = "Novira Cymru North", Reputation = 32, Nation = "Pays de Galles" }
            .Adapt<CompetitionInfo>(_config);

        Assert.Equal(29236869, league.Id);
        Assert.Equal("Pays de Galles", league.Nation);
        Assert.Equal(32, league.Reputation);
        Assert.False(league.IsUserLeague);
    }

    [Fact]
    public void Color_groups_and_league_table_api_responses_map_cleanly()
    {
        var zone = new BridgeLeagueColorGroupDto { Id = 1, ShortName = "UCL" }.Adapt<LeagueZone>(_config);
        Assert.Equal((1, "UCL"), (zone.Id, zone.Label));

        var apiConfig = new TypeAdapterConfig();
        new Api.Mappings.MappingConfig().Register(apiConfig);

        var response = new LeagueTable
        {
            Competition = new CompetitionInfo { Id = 11, Name = "Premier League", IsUserLeague = true },
            Season = "2028/29",
            Stage = "League Table",
            Zones = [],
            Rows =
            [
                new LeagueTableRow { Position = 1, TeamId = 741, Team = "Wrexham", IsUserTeam = true, Points = 51 },
                new LeagueTableRow { Position = 2, TeamId = 676, Team = "Liverpool", IsUserTeam = false, Points = 47 }
            ]
        }.Adapt<LeagueTableResponse>(apiConfig);

        Assert.Equal(2, response.TeamCount);
        Assert.Null(response.Zones);
        Assert.True(response.Rows[0].IsUserTeam);
        Assert.Null(response.Rows[1].IsUserTeam);
    }

    [Fact]
    public void A_league_table_row_maps_standings_form_zone_and_fate()
    {
        var row = new BridgeLeagueTableRowDto
        {
            TeamId = 741,
            TeamName = "Wrexham",
            RecentFormValues = [3, 2, 1, 0, 3],
            Position = 1,
            Played = 24,
            Won = 15,
            Drawn = 6,
            Lost = 3,
            GoalsFor = 43,
            GoalsAgainst = 19,
            GoalDifference = 24,
            Points = 51,
            ColorGroupId = 1,
            LeagueFate = new BridgeLeagueFateDto
            {
                Name = "Q1",
                Description = "Qualified as 1st seed"
            }
        }.Adapt<LeagueTableRow>(_config);

        Assert.Equal(1, row.Position);
        Assert.Equal(741, row.TeamId);
        Assert.Equal("Wrexham", row.Team);
        Assert.Equal(24, row.Played);
        Assert.Equal(15, row.Won);
        Assert.Equal(6, row.Drawn);
        Assert.Equal(3, row.Lost);
        Assert.Equal(43, row.GoalsFor);
        Assert.Equal(19, row.GoalsAgainst);
        Assert.Equal(24, row.GoalDifference);
        Assert.Equal(51, row.Points);
        Assert.Equal("WDDLW", row.Form);
        Assert.Equal(1, row.ZoneId);
        Assert.Equal("Q1", row.Fate);
        Assert.Equal("Qualified as 1st seed", row.FateDescription);
    }

    [Fact]
    public void A_league_table_row_leaves_empty_form_zone_and_fate_null()
    {
        var row = new BridgeLeagueTableRowDto
        {
            TeamId = 676,
            TeamName = "Liverpool",
            RecentFormValues = [],
            Position = 2,
            ColorGroupId = 0,
            LeagueFate = new BridgeLeagueFateDto { Name = "", Description = "" }
        }.Adapt<LeagueTableRow>(_config);

        Assert.Null(row.Form);
        Assert.Null(row.ZoneId);
        Assert.Null(row.Fate);
        Assert.Null(row.FateDescription);
    }

    [Fact]
    public void Combined_home_and_away_splits_enrich_an_existing_row_without_overwriting_it()
    {
        var row = new LeagueTableRow
        {
            Position = 1,
            TeamId = 741,
            Team = "Wrexham",
            Played = 24,
            Points = 51,
            Form = "WWWDW"
        };

        new BridgeLeagueCombinedRowDto
        {
            TeamId = 741,
            HomeLeagueGamesWon = 9,
            HomeLeagueGamesDrawn = 3,
            HomeLeagueGamesLost = 1,
            HomeLeagueGoalsFor = 23,
            HomeLeagueGoalsAgainst = 9,
            AwayLeagueGamesWon = 6,
            AwayLeagueGamesDrawn = 3,
            AwayLeagueGamesLost = 2,
            AwayLeagueGoalsFor = 20,
            AwayLeagueGoalsAgainst = 10
        }.Adapt(row, _config);

        Assert.Equal("Wrexham", row.Team);
        Assert.Equal(51, row.Points);
        Assert.Equal("WWWDW", row.Form);
        Assert.NotNull(row.Home);
        Assert.Equal((13, 9, 3, 1, 23, 9, 14),
            (row.Home!.Played, row.Home.Won, row.Home.Drawn, row.Home.Lost, row.Home.GoalsFor, row.Home.GoalsAgainst, row.Home.GoalDifference));
        Assert.NotNull(row.Away);
        Assert.Equal((11, 6, 3, 2, 20, 10, 10),
            (row.Away!.Played, row.Away.Won, row.Away.Drawn, row.Away.Lost, row.Away.GoalsFor, row.Away.GoalsAgainst, row.Away.GoalDifference));
    }

    [Fact]
    public void Cup_ties_map_normal_extra_time_penalties_aggregate_and_in_progress_ties()
    {
        var normal = new BridgeCupTieDto
        {
            HomeTeamId = 728,
            HomeTeamName = "Spurs",
            AwayTeamId = 676,
            AwayTeamName = "Liverpool",
            HomeScore = 5,
            AwayScore = 2,
            HomeResultTypeRaw = 1,
            AwayResultTypeRaw = 10,
            ScoreType = 1,
            FixtureDate = "2029-01-07"
        }.Adapt<CupTie>(_config);

        Assert.True(normal.IsComplete);
        Assert.Equal(728, normal.WinnerTeamId);
        Assert.Equal("Spurs", normal.Winner);
        Assert.Null(normal.DecidedBy);
        Assert.Equal("2029-01-07", normal.Date);

        var extraTime = new BridgeCupTieDto
        {
            HomeTeamId = 616,
            HomeTeamName = "Bradford",
            AwayTeamId = 650,
            AwayTeamName = "Everton",
            HomeScore = 1,
            AwayScore = 0,
            HomeResultTypeRaw = 2,
            AwayResultTypeRaw = 10,
            ScoreType = 1
        }.Adapt<CupTie>(_config);

        Assert.True(extraTime.IsComplete);
        Assert.Equal(616, extraTime.WinnerTeamId);
        Assert.Equal(CupTieDecision.ExtraTime, extraTime.DecidedBy);

        var penalties = new BridgeCupTieDto
        {
            HomeTeamId = 609,
            HomeTeamName = "Birmingham",
            AwayTeamId = 741,
            AwayTeamName = "Wrexham",
            HomeScore = 3,
            AwayScore = 3,
            HomeResultTypeRaw = 10,
            AwayResultTypeRaw = 3,
            ScoreType = 1
        }.Adapt<CupTie>(_config);

        Assert.True(penalties.IsComplete);
        Assert.Equal(741, penalties.WinnerTeamId);
        Assert.Equal("Wrexham", penalties.Winner);
        Assert.Equal(CupTieDecision.Penalties, penalties.DecidedBy);

        var twoLegComplete = new BridgeCupTieDto
        {
            HomeTeamId = 1,
            HomeTeamName = "Panathinaikos",
            AwayTeamId = 2,
            AwayTeamName = "Raków",
            HomeScore = 2,
            AwayScore = 1,
            AggregateHomeScore = "5",
            AggregateAwayScore = "2",
            HomeResultTypeRaw = 7,
            AwayResultTypeRaw = 10,
            ScoreType = 1
        }.Adapt<CupTie>(_config);

        Assert.True(twoLegComplete.IsComplete);
        Assert.Equal((5, 2), (twoLegComplete.AggregateHomeScore, twoLegComplete.AggregateAwayScore));
        Assert.Equal(1, twoLegComplete.WinnerTeamId);
        Assert.Null(twoLegComplete.DecidedBy);

        var firstLegOnly = new BridgeCupTieDto
        {
            HomeTeamId = 676,
            HomeTeamName = "Liverpool",
            AwayTeamId = 741,
            AwayTeamName = "Wrexham",
            HomeScore = 2,
            AwayScore = 1,
            AggregateHomeScore = "2",
            AggregateAwayScore = "1",
            HomeResultTypeRaw = 1,
            AwayResultTypeRaw = 10,
            ScoreType = 0
        }.Adapt<CupTie>(_config);

        Assert.False(firstLegOnly.IsComplete);
        Assert.Null(firstLegOnly.WinnerTeamId);
        Assert.Null(firstLegOnly.Winner);
        Assert.Null(firstLegOnly.DecidedBy);
    }

    [Fact]
    public void Cup_bracket_api_response_omits_unloaded_ties_and_false_user_flags()
    {
        var apiConfig = new TypeAdapterConfig();
        new Api.Mappings.MappingConfig().Register(apiConfig);

        var response = new CupBracket
        {
            Competition = new CompetitionInfo { Id = 1301427, Name = "Carabao Cup" },
            Season = "2028/29",
            Rounds =
            [
                new CupRound { Name = "First Round", TieCount = 36, TiesLoaded = false },
                new CupRound
                {
                    Name = "Quarter Final",
                    TieCount = 2,
                    TiesLoaded = true,
                    Ties =
                    [
                        new CupTie
                        {
                            HomeTeamId = 609,
                            HomeTeam = "Birmingham",
                            AwayTeamId = 741,
                            AwayTeam = "Wrexham",
                            InvolvesUserTeam = true,
                            IsComplete = true,
                            WinnerTeamId = 741,
                            Winner = "Wrexham",
                            DecidedBy = CupTieDecision.Penalties
                        },
                        new CupTie
                        {
                            HomeTeamId = 650,
                            HomeTeam = "Everton",
                            AwayTeamId = 617,
                            AwayTeam = "Brentford",
                            InvolvesUserTeam = false,
                            IsComplete = true,
                            WinnerTeamId = 650,
                            Winner = "Everton"
                        }
                    ]
                }
            ]
        }.Adapt<CupBracketResponse>(apiConfig);

        Assert.Equal(2, response.RoundCount);
        Assert.Null(response.Rounds[0].Ties);
        Assert.NotNull(response.Rounds[1].Ties);
        Assert.True(response.Rounds[1].Ties![0].InvolvesUserTeam);
        Assert.Equal("Penalties", response.Rounds[1].Ties![0].DecidedBy);
        Assert.Null(response.Rounds[1].Ties![1].InvolvesUserTeam);
        Assert.Null(response.Rounds[1].Ties![1].DecidedBy);
    }
}
