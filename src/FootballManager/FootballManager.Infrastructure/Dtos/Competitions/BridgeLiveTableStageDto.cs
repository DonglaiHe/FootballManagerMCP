using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Competitions;

/// <summary>One stage entry from a competition's CurrentLiveTableStages list.</summary>
internal sealed class BridgeLiveTableStageDto
{
    [JsonPropertyName(CompetitionConstants.LiveTableStageName)]
    public string? Name { get; set; }

    [JsonPropertyName(CompetitionConstants.LiveTableStageRef)]
    public BridgeReferenceDto? Stage { get; set; }
}
