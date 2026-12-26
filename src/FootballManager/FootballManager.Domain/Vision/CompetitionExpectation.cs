namespace FootballManager.Domain.Vision;

public sealed class CompetitionExpectation
{
    public int CompetitionId { get; set; }
    public required string Competition { get; set; }
    public bool? NotJudged { get; set; }
    public string? Selected { get; set; }
}
