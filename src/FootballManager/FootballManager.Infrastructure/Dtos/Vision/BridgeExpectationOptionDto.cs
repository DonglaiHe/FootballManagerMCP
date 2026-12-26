using System.Text.Json.Serialization;

namespace FootballManager.Infrastructure.Dtos.Vision;

internal sealed class BridgeExpectationOptionDto
{
    [JsonPropertyName("ClubSeasonExpectationsPotentialExpectationsIsOptionSelected")]
    public bool? Selected { get; set; }

    [JsonPropertyName("ClubSeasonExpectationsPotentialExpectationsOption")]
    public BridgeExpectationValueDto? Option { get; set; }
}
