namespace FootballManager.Api.Responses.Competitions;

/// <summary>A team's home or away league record.</summary>
public class LeagueTableSplitResponse
{
    public int Played { get; set; }

    public int Won { get; set; }

    public int Drawn { get; set; }

    public int Lost { get; set; }

    public int GoalsFor { get; set; }

    public int GoalsAgainst { get; set; }

    public int GoalDifference { get; set; }
}
