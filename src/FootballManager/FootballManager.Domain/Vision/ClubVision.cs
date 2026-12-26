namespace FootballManager.Domain.Vision;

public sealed class ClubVision
{
    public required string CurrentObjective { get; set; }
    public required string LongTermObjective { get; set; }
    public required string LongTermSeason { get; set; }
    public List<CompetitionExpectation> Competitions { get; set; } = [];
}
