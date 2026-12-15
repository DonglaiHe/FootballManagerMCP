namespace FootballManager.Api.Responses.Competitions;

/// <summary>A qualification, play-off, or relegation band on a league table.</summary>
public class LeagueZoneResponse
{
    public int Id { get; set; }

    public string Label { get; set; } = string.Empty;
}
