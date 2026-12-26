using FootballManager.Domain.Vision;
using FootballManager.Infrastructure.Dtos.Vision;
using Mapster;

namespace FootballManager.Tests;

public class ClubVisionTests
{
    [Theory]
    [InlineData(false, true, false, "Example B")]
    [InlineData(false, true, true, null)]
    [InlineData(true, true, false, null)]
    [InlineData(false, false, false, null)]
    [InlineData(null, true, false, null)]
    public void A_target_requires_one_explicit_selection(bool? first, bool second, bool excluded, string? expected)
    {
        var config = new TypeAdapterConfig();
        new Infrastructure.Mappings.MappingConfig().Register(config);
        var row = new BridgeExpectationDto
        {
            CompetitionId = 42, Competition = "Example Cup", NotJudged = excluded,
            Options =
            [
                new() { Selected = first, Option = new() { DisplayValue = "Example A" } },
                new() { Selected = second, Option = new() { DisplayValue = "Example B" } }
            ]
        };
        var result = row.Adapt<CompetitionExpectation>(config);
        Assert.Equal(42, result.CompetitionId);
        Assert.Equal("Example Cup", result.Competition);
        Assert.Equal(expected, result.Selected);
    }
}
