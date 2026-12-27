using FootballManager.CareerEntry;

namespace FootballManager.Tests;

public class CareerControlRuleTests
{
    private const string Json = """
        [{"Panel":"ExampleTool","Container":"Form","Within":"Question","Kind":"button",
          "Name":"Forward","Event":"Advance","Role":"next"}]
        """;

    [Fact]
    public void Invalid_json_disables_controls()
    {
        Assert.Empty(CareerControlRule.Parse("[{"));
        Assert.Empty(CareerControlRule.Parse("[null]"));
    }

    [Fact]
    public void Leave_only_a_completed_editor_for_the_same_message()
    {
        const string json = """{"values":{"UniqueId":9,"NewsHasResponded":true,"SpeakTo.Actions.HasRequiredAction":false}}""";
        string[] panels = ["GameWorldBackground", "OverviewTitleBar", "PortalScreen", "OnThePitchSetPiecesTool"];
        bool Allowed(string record = json, bool wizard = false, int editors = 1, int opened = 9,
            string step = "BeginSetPiecesWizard") => MessageNavigation.CanLeaveSetPieces(panels, opened, 9, step,
                System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(record), wizard, editors);
        Assert.True(Allowed());
        Assert.False(Allowed(json.Replace("true", "false")));
        Assert.False(Allowed(json.Replace("false", "true")));
        Assert.False(Allowed(json.Replace("9", "8")));
        Assert.False(Allowed(wizard: true));
        Assert.False(Allowed(editors: 0));
        Assert.False(Allowed(editors: 2));
        Assert.False(Allowed(opened: 8));
        Assert.False(Allowed(step: "StartSetPiecesInduction"));
        panels = [.. panels, "Dialog"];
        Assert.False(Allowed());
    }

    [Fact]
    public void Form_requires_a_single_unobstructed_tool()
    {
        var rule = Assert.Single(CareerControlRule.Parse(Json));
        string[] panels = ["GameWorldBackground", "OverviewTitleBar", "PortalScreen", "ExampleTool"];
        Assert.True(rule.OnScreen(panels));
        Assert.False(rule.OnScreen([.. panels, "Dialog"]));
        Assert.False(rule.OnScreen([.. panels, "ExampleTool"]));
        Assert.False(rule.OnScreen([.. panels, "MatchScreen"]));
        Assert.False(rule.OnScreen(panels[..3]));
        Assert.False(rule.OnScreen(panels[1..]));
    }

    [Fact]
    public void Exact_control_and_event_must_match_inside_the_form()
    {
        var rule = Assert.Single(CareerControlRule.Parse(Json));
        Assert.True(rule.Matches("button", "Forward", [], ["Question", "Form"], "Advance"));
        Assert.False(rule.Matches("button", "Forward", [], ["Question"], "Commit"));
        Assert.False(rule.Matches("button", "Forward", [], ["Question"], null));
        Assert.False(rule.Matches("button", "Forward", [], ["OtherQuestion"], "Advance"));
        Assert.False(rule.Matches("button", "ForwardAll", [], ["Question"], "Advance"));
        Assert.False(rule.Matches("radio", "Forward", [], ["Question"], "Advance"));
    }

    [Theory]
    [InlineData("ExampleTool", "PortalScreen")]
    [InlineData("ExampleTool", "*Tool")]
    [InlineData("Forward", "*")]
    [InlineData("Advance", "")]
    [InlineData("button", "text")]
    [InlineData("next", "answer")]
    public void Reject_unbounded_or_unsupported_rules(string from, string to)
    {
        Assert.Empty(CareerControlRule.Parse(Json.Replace(from, to)));
    }

    [Theory]
    [InlineData("radio", "choice")]
    [InlineData("check", "choice")]
    [InlineData("toggle", "choice")]
    [InlineData("dropdown", "select")]
    [InlineData("list", "select")]
    [InlineData("scroll", "scroll")]
    public void Reuse_the_same_form_for_different_control_types(string kind, string role)
    {
        var rule = Assert.Single(CareerControlRule.Parse(Json.Replace("button", kind)
            .Replace("next", role).Replace("\"Name\":\"Forward\",\"Event\":\"Advance\"", "\"Class\":\"row\"")));
        Assert.True(rule.Matches(kind, "", ["row"], ["Question"], null));
        Assert.False(rule.Matches(kind, "", ["other-row"], ["Question"], null));
    }
}
