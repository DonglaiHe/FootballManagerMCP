using System.Text.Json.Serialization;

namespace FootballManager.Infrastructure.Dtos.Vision;

internal sealed class BridgeClubVisionDto
{
    [JsonPropertyName("CanViewClubVision")]
    public bool? Visible { get; set; }

    [JsonPropertyName("VisionObjectiveThisYearObjective.VisionObjectiveName")]
    public string? CurrentObjective { get; set; }

    [JsonPropertyName("VisionObjectiveFinalYearObjective.VisionObjectiveName")]
    public string? LongTermObjective { get; set; }

    [JsonPropertyName("VisionObjectiveFinalYearObjective.VisionObjectiveYearString")]
    public string? LongTermSeason { get; set; }

    [JsonPropertyName("ClubVisionMeetingSeasonExpectations.ClubSeasonExpectationsNumberCompetitions")]
    public int? Count { get; set; }
}
