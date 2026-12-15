using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Competitions;

/// <summary>Metadata for a competition stage resolved with stage contexts.</summary>
internal sealed class BridgeCompetitionStageDto
{
    [JsonPropertyName(CompetitionConstants.StageName)]
    public string? StageName { get; set; }

    [JsonPropertyName(CompetitionConstants.IsLeagueStage)]
    public bool? IsLeagueStage { get; set; }

    [JsonPropertyName(CompetitionConstants.IsCupStage)]
    public bool? IsCupStage { get; set; }
}
