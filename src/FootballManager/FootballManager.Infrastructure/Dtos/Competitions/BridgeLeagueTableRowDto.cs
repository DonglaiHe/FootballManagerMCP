using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Competitions;

/// <summary>One row of a stage's LeagueTable list.</summary>
internal sealed class BridgeLeagueTableRowDto
{
    [JsonPropertyName(CompetitionConstants.TableTeamId)]
    public int? TeamId { get; set; }

    [JsonPropertyName(CompetitionConstants.TableTeamName)]
    public string? TeamName { get; set; }

    [JsonPropertyName(CompetitionConstants.TableTeamForm)]
    public List<int>? RecentFormValues { get; set; }

    [JsonPropertyName(CompetitionConstants.TablePosition)]
    public int? Position { get; set; }

    [JsonPropertyName(CompetitionConstants.LeagueGamesPlayed)]
    public int? Played { get; set; }

    [JsonPropertyName(CompetitionConstants.LeagueGamesWon)]
    public int? Won { get; set; }

    [JsonPropertyName(CompetitionConstants.LeagueGamesDrawn)]
    public int? Drawn { get; set; }

    [JsonPropertyName(CompetitionConstants.LeagueGamesLost)]
    public int? Lost { get; set; }

    [JsonPropertyName(CompetitionConstants.LeagueGoalsFor)]
    public int? GoalsFor { get; set; }

    [JsonPropertyName(CompetitionConstants.LeagueGoalsAgainst)]
    public int? GoalsAgainst { get; set; }

    [JsonPropertyName(CompetitionConstants.LeagueGoalDifference)]
    public int? GoalDifference { get; set; }

    [JsonPropertyName(CompetitionConstants.LeaguePoints)]
    public int? Points { get; set; }

    [JsonPropertyName(CompetitionConstants.LeagueTableColorGroupId)]
    public int? ColorGroupId { get; set; }

    [JsonPropertyName(CompetitionConstants.LeagueFate)]
    public BridgeLeagueFateDto? LeagueFate { get; set; }
}
