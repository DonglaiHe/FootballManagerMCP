namespace FootballManager.Domain.Competitions;

/// <summary>One knockout round in a cup bracket.</summary>
public class CupRound
{
    public string Name { get; set; } = string.Empty;

    public int TieCount { get; set; }

    public string? DrawDate { get; set; }

    /// <summary>Whether the round's ties were read from the game (early rounds with many ties may be summarized).</summary>
    public bool TiesLoaded { get; set; }

    public List<CupTie> Ties { get; set; } = [];
}
