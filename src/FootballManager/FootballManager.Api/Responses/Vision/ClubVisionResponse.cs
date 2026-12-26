namespace FootballManager.Api.Responses.Vision;

public sealed class ClubVisionResponse
{
    public required string CurrentObjective { get; set; }
    public required string LongTermObjective { get; set; }
    public required string LongTermSeason { get; set; }
    public List<CompetitionExpectationResponse> Competitions { get; set; } = [];
}
