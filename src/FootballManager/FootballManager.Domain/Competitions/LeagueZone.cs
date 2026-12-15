namespace FootballManager.Domain.Competitions;

/// <summary>A qualification, play-off, or relegation band on a league table.</summary>
public class LeagueZone
{
    public int Id { get; set; }

    public string Label { get; set; } = string.Empty;
}
