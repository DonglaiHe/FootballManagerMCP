using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Competitions;

/// <summary>The name and current season label on a competition.</summary>
internal sealed class BridgeCompetitionSeasonDto
{
    [JsonPropertyName(GameConstants.Name)]
    public string? Name { get; set; }

    [JsonPropertyName(CompetitionConstants.SeasonName)]
    public string? SeasonName { get; set; }
}
