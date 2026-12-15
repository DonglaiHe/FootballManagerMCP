namespace FootballManager.Api.Responses.Competitions;

/// <summary>A cup competition's knockout rounds and ties.</summary>
public class CupBracketResponse
{
    public required CompetitionResponse Competition { get; set; }

    public string? Season { get; set; }

    public int RoundCount { get; set; }

    public List<CupRoundResponse> Rounds { get; set; } = [];
}
