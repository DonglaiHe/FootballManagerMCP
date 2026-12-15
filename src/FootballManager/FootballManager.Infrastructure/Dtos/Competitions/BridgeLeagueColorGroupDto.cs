using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Competitions;

/// <summary>A qualification or relegation color band on a stage's LeagueTableColorGroups list.</summary>
internal sealed class BridgeLeagueColorGroupDto
{
    [JsonPropertyName(CompetitionConstants.LeagueTableColorGroupId)]
    public int? Id { get; set; }

    [JsonPropertyName(CompetitionConstants.ColorGroupShortName)]
    public string? ShortName { get; set; }
}
