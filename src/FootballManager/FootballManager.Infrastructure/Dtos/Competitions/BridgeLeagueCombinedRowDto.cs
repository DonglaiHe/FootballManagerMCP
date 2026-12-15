using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Competitions;

/// <summary>Home and away split counts from a stage's LeagueCombinedTable list.</summary>
internal sealed class BridgeLeagueCombinedRowDto
{
    [JsonPropertyName(CompetitionConstants.TableTeamId)]
    public int? TeamId { get; set; }

    [JsonPropertyName(CompetitionConstants.HomeLeagueGamesWon)]
    public int? HomeLeagueGamesWon { get; set; }

    [JsonPropertyName(CompetitionConstants.HomeLeagueGamesDrawn)]
    public int? HomeLeagueGamesDrawn { get; set; }

    [JsonPropertyName(CompetitionConstants.HomeLeagueGamesLost)]
    public int? HomeLeagueGamesLost { get; set; }

    [JsonPropertyName(CompetitionConstants.HomeLeagueGoalsFor)]
    public int? HomeLeagueGoalsFor { get; set; }

    [JsonPropertyName(CompetitionConstants.HomeLeagueGoalsAgainst)]
    public int? HomeLeagueGoalsAgainst { get; set; }

    [JsonPropertyName(CompetitionConstants.AwayLeagueGamesWon)]
    public int? AwayLeagueGamesWon { get; set; }

    [JsonPropertyName(CompetitionConstants.AwayLeagueGamesDrawn)]
    public int? AwayLeagueGamesDrawn { get; set; }

    [JsonPropertyName(CompetitionConstants.AwayLeagueGamesLost)]
    public int? AwayLeagueGamesLost { get; set; }

    [JsonPropertyName(CompetitionConstants.AwayLeagueGoalsFor)]
    public int? AwayLeagueGoalsFor { get; set; }

    [JsonPropertyName(CompetitionConstants.AwayLeagueGoalsAgainst)]
    public int? AwayLeagueGoalsAgainst { get; set; }
}
