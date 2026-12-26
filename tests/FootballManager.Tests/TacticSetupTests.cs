using FootballManager.CareerEntry;

namespace FootballManager.Tests;

public sealed class TacticSetupTests
{
    private static readonly string[] Panels = ["GameWorldBackground", "OverviewTitleBar", "TacticalPlannerTool"];

    [Theory]
    [InlineData("PortalScreen")]
    [InlineData("TutorialDialog")]
    [InlineData("GenericModalDialog")]
    [InlineData("TacticalPlannerTool")]
    [InlineData("LoadingScreen")]
    [InlineData("Unknown")]
    public void Reject_ambiguous_or_obscured_planners(string extra)
    {
        Assert.False(CareerSession.PlannerOnly([.. Panels, extra]));
    }

    [Fact]
    public void Require_the_complete_planner()
    {
        Assert.True(CareerSession.PlannerOnly([.. Panels, "Watermark", "GameVersion"]));
        foreach (var panel in Panels)
        {
            Assert.False(CareerSession.PlannerOnly(Panels.Where(x => x != panel).ToArray()));
        }
    }

    [Fact]
    public void Inspection_has_no_write_parameters()
    {
        var read = new UiRequest("tacticSetup");
        Assert.Null(read.Invalid());
        Assert.NotNull((read with { Apply = true }).Invalid());
        Assert.NotNull((read with { Value = "Other" }).Invalid());
        Assert.NotNull((read with { IncludeMenu = true }).Invalid());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Preview_and_apply_require_typed_tickets(bool apply)
    {
        var ticket = new DialogTicket(42, 2, false, 100);
        var request = new UiRequest("selectTactic", ticket.Options[1], apply, DialogId: ticket.Id);
        Assert.Null(request.Invalid());
        Assert.NotNull((request with { DialogId = null }).Invalid());
        Assert.NotNull((request with { Id = null }).Invalid());
        Assert.NotNull((request with { Index = 0 }).Invalid());
        Assert.NotNull((request with { MessageId = 1 }).Invalid());
        Assert.NotNull((request with { Under = "elsewhere" }).Invalid());
        Assert.Equal(-1, ticket.Resolve(request.DialogId, request.Id, 43, 101, apply));
        Assert.Equal(1, ticket.Resolve(request.DialogId, request.Id, 42, 102, apply));
        Assert.Equal(apply ? -1 : 1, ticket.Resolve(request.DialogId, request.Id, 42, 103, false));
    }
}
