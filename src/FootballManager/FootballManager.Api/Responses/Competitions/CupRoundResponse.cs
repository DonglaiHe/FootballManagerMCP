namespace FootballManager.Api.Responses.Competitions;

/// <summary>One knockout round in a cup bracket.</summary>
public class CupRoundResponse
{
    public string Name { get; set; } = string.Empty;

    public int TieCount { get; set; }

    public string? DrawDate { get; set; }

    /// <summary>Ties for the round; omitted when the round has not been drawn or early large rounds were skipped.</summary>
    public List<CupTieResponse>? Ties { get; set; }
}
