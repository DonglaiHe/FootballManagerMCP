namespace FootballManager.Api.Responses.Competitions;

/// <summary>A competition's league or league-phase standings.</summary>
public class LeagueTableResponse
{
    public required CompetitionResponse Competition { get; set; }

    public string? Season { get; set; }

    public string? Stage { get; set; }

    public int TeamCount { get; set; }

    /// <summary>Qualification, play-off, or relegation bands on the table, by color group id; omitted when none are defined.</summary>
    public List<LeagueZoneResponse>? Zones { get; set; }

    public List<LeagueTableRowResponse> Rows { get; set; } = [];
}
