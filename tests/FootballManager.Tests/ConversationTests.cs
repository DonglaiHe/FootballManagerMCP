using FootballManager.CareerEntry;
using System.Text.Json;

namespace FootballManager.Tests;

public class ConversationTests
{
    [Theory]
    [InlineData("PortalMessagesTool")]
    [InlineData("CompetitionsOverviewTool")]
    [InlineData("NewsTransfersHubSite")]
    public void Overview_requires_one_known_page(string page)
    {
        string[] panels = ["GameWorldBackground", "PortalScreen", "OverviewTitleBar", page];
        Assert.True(CareerSession.CanReturnToOverview(panels));
        Assert.False(CareerSession.CanReturnToOverview([.. panels, "ProcessingCard"]));
        Assert.False(CareerSession.CanReturnToOverview([.. panels, "PortalMessagesTool"]));
        Assert.False(CareerSession.CanReturnToOverview(panels[1..]));
        Assert.False(CareerSession.CanReturnToOverview(panels[..3]));
    }

    private static JsonElement Record(bool press, int action, object reference, int eventId = 0, bool disabled = false)
    {
        var entry = new
        {
            ActionTitle = "Invitation", NewsAction = action, Event = eventId, IsSimpleButton = true,
            IsNewsActionButton = true, IsOpenPanelAction = press, IsDisabled = disabled, IsHeader = false,
            IsExitButton = false, IsContinueMatchFlowButton = false, IsPopupButton = false,
            ActionDataReferences = new[] { new { NewsItemActionParameter = 0, NewsItemActionDataReference = reference } }
        };
        return JsonSerializer.SerializeToElement(new Dictionary<string, object>
        {
            ["values"] = new Dictionary<string, object>
            {
                ["UniqueId"] = 77, ["NewsHasResponded"] = false, ["SpeakTo.Actions.HasRequiredAction"] = press,
                ["SpeakTo.Actions.ActionsForButtonsList"] = press
                    ? new object[] { entry, new { ActionTitle = "Decline", IsSimpleButton = false } }
                    : new object[] { entry }
            }
        });
    }

    [Fact]
    public void Press_invitation_must_reference_the_active_message()
    {
        string?[] Read(JsonElement record) => MessageNavigation.Read(record, 77, ["Decline", "Invitation"]);
        Assert.Equal(new string?[] { null, "AttendPressConference" }, Read(Record(true, 15, 77)));
        Assert.Null(Read(Record(true, 15, 78))[1]);
        Assert.Null(Read(Record(true, 15, 77, 1))[1]);
        Assert.Null(Read(Record(true, 15, 77, disabled: true))[1]);
        Assert.Null(Read(Record(true, 33, 77))[1]);
        Assert.Empty(MessageNavigation.Read(Record(true, 15, 77), 77, ["Invitation"]));
    }

    [Fact]
    public void Optional_conversation_requires_the_specific_human_introduction()
    {
        string?[] Read(int topic = 9043, bool human = true, int action = 33) =>
            MessageNavigation.Read(Record(false, action,
                new { ConversationInteractionTopic = topic, ConversationHumanInstigated = human }), 77, ["Invitation"]);
        Assert.Equal("IntroduceToTeam", Assert.Single(Read()));
        Assert.Empty(Read(9044));
        Assert.Empty(Read(human: false));
        Assert.Empty(Read(action: 15));
        Assert.Empty(Read(action: 171));
    }

    [Fact]
    public void Conversation_requires_exact_panel_set_and_opening_action()
    {
        const string profile = """
            [{"Panel":"TeamSpeakToDynamicCard","Container":"Topic","Within":"Answers","Kind":"button","Role":"reply",
              "Name":"Respond","Class":"response","Event":"Speak","Invitation":"IntroduceToTeam","Panels":["GameWorldBackground","TeamSpeakToDynamicCard"]}]
            """;
        var rule = Assert.Single(CareerControlRule.Parse(profile));
        string[] panels = ["TeamSpeakToDynamicCard", "GameWorldBackground"];
        Assert.True(rule.OnScreen(panels, "IntroduceToTeam"));
        Assert.False(rule.OnScreen(panels));
        Assert.False(rule.OnScreen(panels, "AttendPressConference"));
        Assert.False(rule.OnScreen([.. panels, "Dialog"], "IntroduceToTeam"));
        Assert.False(rule.OnScreen(["Meeting", "Meeting"], "IntroduceToTeam"));
        Assert.True(rule.Matches("button", "Respond", ["response"], ["Answers"], "Speak"));
        Assert.False(rule.Matches("button", "Respond", ["response"], ["Answers"], "Different"));
        Assert.Empty(CareerControlRule.Parse(profile.Replace("IntroduceToTeam", "Any")));
        Assert.Empty(CareerControlRule.Parse(profile.Replace("TeamSpeakToDynamicCard", "PortalScreen")));
        Assert.Empty(CareerControlRule.Parse(profile.Replace("IntroduceToTeam", "AttendPressConference")));
        Assert.Empty(CareerControlRule.Parse(profile.Replace("Speak", "")));
    }
}
