using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Domain.Vision;
using FootballManager.Infrastructure.Dtos.Vision;
using Mapster;

namespace FootballManager.Infrastructure.Clients;

internal sealed class ClubVisionBridgeClient(GameBridge bridge) : IClubVisionGameClient
{
    public async Task<ClubVision> GetClubVisionAsync(CancellationToken cancellationToken = default)
    {
        var query = BridgeQuery.FromHuman().Base("Club").WithHumanAndTeam()
            .Context("VisionIsUsingPerformanceData", false).Props([
                "CanViewClubVision",
                "VisionObjectiveThisYearObjective.VisionObjectiveName",
                "VisionObjectiveFinalYearObjective.VisionObjectiveName",
                "VisionObjectiveFinalYearObjective.VisionObjectiveYearString",
                "ClubVisionMeetingSeasonExpectations.ClubSeasonExpectationsNumberCompetitions"
            ]);
        var summary = (await bridge.GetRecordAsync<BridgeClubVisionDto>(query, cancellationToken)).Values;
        if (summary.Visible != true || string.IsNullOrWhiteSpace(summary.CurrentObjective) ||
            string.IsNullOrWhiteSpace(summary.LongTermObjective) || string.IsNullOrWhiteSpace(summary.LongTermSeason) ||
            summary.Count is null or < 0)
        {
            throw new GameUnavailableException("Club vision is unavailable or incomplete.");
        }

        var vision = summary.Adapt<ClubVision>();
        if (summary.Count == 0)
        {
            return vision;
        }

        // The list is resolved from Human, not from the base record of the overview query.
        var rows = await bridge.GetListAsync<BridgeExpectationDto>(BridgeQuery.FromHuman().WithHumanAndTeam()
            .List("Club.ClubVisionMeetingSeasonExpectations.ClubSeasonExpectationsCompetitionList")
            .Props(["ClubSeasonExpectationsCompetition.UniqueId", "ClubSeasonExpectationsCompetition.Name",
                "ClubSeasonExpectationsUserSetToNotJudged", "ClubSeasonExpectationsPotentialExpectationsOptionsList"]),
            cancellationToken);
        if (rows.Items.Count != summary.Count || rows.Items.Select(x => x.Values.CompetitionId).Distinct().Count() != summary.Count)
        {
            throw new GameUnavailableException("The competition list changed or is incomplete.");
        }
        foreach (var row in rows.Items)
        {
            var data = row.Values;
            if (data.CompetitionId is null || string.IsNullOrWhiteSpace(data.Competition) || data.NotJudged == null)
            {
                throw new GameUnavailableException("Competition details unavailable.");
            }
            vision.Competitions.Add(data.Adapt<CompetitionExpectation>());
        }
        return vision;
    }
}
