using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Competitions;

/// <summary>Metadata for a cup round resolved from a competition stage.</summary>
internal sealed class BridgeCupStageDto
{
    [JsonPropertyName(CompetitionConstants.StageName)]
    public string? StageName { get; set; }

    [JsonPropertyName(CompetitionConstants.IsLeagueStage)]
    public bool? IsLeagueStage { get; set; }

    [JsonPropertyName(CompetitionConstants.IsCupStage)]
    public bool? IsCupStage { get; set; }

    [JsonPropertyName(CompetitionConstants.CupTieCount)]
    public int? CupTieCount { get; set; }

    [JsonPropertyName(CompetitionConstants.DrawDateString)]
    public string? DrawDateString { get; set; }
}
