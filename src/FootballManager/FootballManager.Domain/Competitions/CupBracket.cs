namespace FootballManager.Domain.Competitions;

/// <summary>A cup competition's knockout rounds and ties.</summary>
public class CupBracket
{
    public CompetitionInfo Competition { get; set; } = new() { Name = string.Empty };

    public string? Season { get; set; }

    public List<CupRound> Rounds { get; set; } = [];
}
