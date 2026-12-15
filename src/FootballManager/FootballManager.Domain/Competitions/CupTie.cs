namespace FootballManager.Domain.Competitions;

/// <summary>One knockout tie in a cup competition round.</summary>
public class CupTie
{
    public int? HomeTeamId { get; set; }

    public string HomeTeam { get; set; } = string.Empty;

    public int? AwayTeamId { get; set; }

    public string AwayTeam { get; set; } = string.Empty;

    public bool InvolvesUserTeam { get; set; }

    public string? Date { get; set; }

    public int? HomeScore { get; set; }

    public int? AwayScore { get; set; }

    public int? AggregateHomeScore { get; set; }

    public int? AggregateAwayScore { get; set; }

    public bool IsComplete { get; set; }

    public int? WinnerTeamId { get; set; }

    public string? Winner { get; set; }

    public CupTieDecision? DecidedBy { get; set; }
}
