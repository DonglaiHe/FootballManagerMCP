namespace FootballManager.Api.Responses.Vision;

public sealed class CompetitionExpectationResponse
{
    public int CompetitionId { get; set; }
    public required string Competition { get; set; }
    public bool? NotJudged { get; set; }
    public string? Selected { get; set; }
}
