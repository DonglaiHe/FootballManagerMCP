namespace FootballManager.Domain.Competitions;

/// <summary>One team's standing row on a league or league-phase table.</summary>
public class LeagueTableRow
{
    public int Position { get; set; }

    public int TeamId { get; set; }

    public string Team { get; set; } = string.Empty;

    public bool IsUserTeam { get; set; }

    public int Played { get; set; }

    public int Won { get; set; }

    public int Drawn { get; set; }

    public int Lost { get; set; }

    public int GoalsFor { get; set; }

    public int GoalsAgainst { get; set; }

    public int GoalDifference { get; set; }

    public int Points { get; set; }

    /// <summary>Last five results in this competition, oldest to newest (e.g. "WWWDW").</summary>
    public string? Form { get; set; }

    public int? ZoneId { get; set; }

    public string? Zone { get; set; }

    public string? Fate { get; set; }

    public string? FateDescription { get; set; }

    public LeagueTableSplit? Home { get; set; }

    public LeagueTableSplit? Away { get; set; }
}
