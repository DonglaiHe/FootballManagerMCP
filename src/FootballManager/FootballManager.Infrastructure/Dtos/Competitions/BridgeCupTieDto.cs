using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Competitions;

/// <summary>One knockout tie from a cup stage's CupTies list.</summary>
internal sealed class BridgeCupTieDto
{
    [JsonPropertyName(CompetitionConstants.TieHomeTeamId)]
    public int? HomeTeamId { get; set; }

    [JsonPropertyName(CompetitionConstants.TieHomeTeamName)]
    public string? HomeTeamName { get; set; }

    [JsonPropertyName(CompetitionConstants.TieAwayTeamId)]
    public int? AwayTeamId { get; set; }

    [JsonPropertyName(CompetitionConstants.TieAwayTeamName)]
    public string? AwayTeamName { get; set; }

    [JsonPropertyName(CompetitionConstants.TieHomeScore)]
    public int? HomeScore { get; set; }

    [JsonPropertyName(CompetitionConstants.TieAwayScore)]
    public int? AwayScore { get; set; }

    [JsonPropertyName(CompetitionConstants.TieAggregateHomeScore)]
    public string? AggregateHomeScore { get; set; }

    [JsonPropertyName(CompetitionConstants.TieAggregateAwayScore)]
    public string? AggregateAwayScore { get; set; }

    [JsonPropertyName(CompetitionConstants.TieHomeResultTypeRaw)]
    public int? HomeResultTypeRaw { get; set; }

    [JsonPropertyName(CompetitionConstants.TieAwayResultTypeRaw)]
    public int? AwayResultTypeRaw { get; set; }

    [JsonPropertyName(CompetitionConstants.TieScoreType)]
    public int? ScoreType { get; set; }

    [JsonPropertyName(CompetitionConstants.TieFixtureDate)]
    public string? FixtureDate { get; set; }
}
