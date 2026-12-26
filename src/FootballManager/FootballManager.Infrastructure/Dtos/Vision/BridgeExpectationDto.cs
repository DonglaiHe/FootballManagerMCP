using System.Text.Json.Serialization;

namespace FootballManager.Infrastructure.Dtos.Vision;

internal sealed class BridgeExpectationDto
{
    [JsonPropertyName("ClubSeasonExpectationsCompetition.UniqueId")]
    public int? CompetitionId { get; set; }

    [JsonPropertyName("ClubSeasonExpectationsCompetition.Name")]
    public string? Competition { get; set; }

    [JsonPropertyName("ClubSeasonExpectationsUserSetToNotJudged")]
    public bool? NotJudged { get; set; }

    [JsonPropertyName("ClubSeasonExpectationsPotentialExpectationsOptionsList")]
    public List<BridgeExpectationOptionDto>? Options { get; set; }
}
