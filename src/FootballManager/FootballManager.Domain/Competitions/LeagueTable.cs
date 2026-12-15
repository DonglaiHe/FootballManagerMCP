namespace FootballManager.Domain.Competitions;

/// <summary>A competition's league or league-phase standings.</summary>
public class LeagueTable
{
    public CompetitionInfo Competition { get; set; } = new() { Name = string.Empty };

    public string? Season { get; set; }

    public string? Stage { get; set; }

    /// <summary>Qualification, play-off, or relegation bands shown on the table, by color group id.</summary>
    public List<LeagueZone> Zones { get; set; } = [];

    public List<LeagueTableRow> Rows { get; set; } = [];
}
