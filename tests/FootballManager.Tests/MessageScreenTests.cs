using FootballManager.CareerEntry;
using System.Text.Json;

namespace FootballManager.Tests;

public class MessageScreenTests
{
    private static readonly string Screen = Guid.NewGuid().ToString("N");
    private static readonly string Option = Guid.NewGuid().ToString("N");

    [Fact]
    public void The_wrapped_bar_reverses_the_list_and_never_exposes_accept_or_negotiate()
    {
        var rows = new[] { ("A", -1, 27), ("B", 108, 0), ("C", 171, 0) };
        var record = JsonSerializer.SerializeToElement(new Dictionary<string, object>
        {
            ["values"] = new Dictionary<string, object>
            {
                ["UniqueId"] = 42, ["NewsHasResponded"] = false, ["SpeakTo.Actions.HasRequiredAction"] = true,
                ["SpeakTo.Actions.ActionsForButtonsList"] = rows.Select(x => new
                {
                    ActionTitle = x.Item1, NewsAction = x.Item2, Event = x.Item3, IsSimpleButton = true,
                    IsNewsActionButton = true, IsOpenPanelAction = true, IsDisabled = false, IsHeader = false,
                    IsExitButton = false, IsContinueMatchFlowButton = false, IsPopupButton = false
                })
            }
        });
        var options = MessageNavigation.Read(record, 42, ["C", "B", "A"]);
        Assert.Equal(new string?[] { "ViewClubVision", null, null }, options);
        Assert.Empty(MessageNavigation.Read(record, 42, ["A", "B", "C"]));
        Assert.Empty(MessageNavigation.Read(record, 42, ["C", "A"]));
    }

    [Fact]
    public void Set_pieces_require_the_exact_event_and_a_pending_enabled_action()
    {
        JsonElement Record(int action = 141, uint eventId = 1231635054, bool responded = false,
            bool disabled = false, bool required = true) =>
            JsonSerializer.SerializeToElement(new Dictionary<string, object>
            {
                ["values"] = new Dictionary<string, object>
                {
                    ["UniqueId"] = 12, ["NewsHasResponded"] = responded,
                    ["SpeakTo.Actions.HasRequiredAction"] = required,
                    ["SpeakTo.Actions.ActionsForButtonsList"] = new[] { new
                    {
                        ActionTitle = "A", NewsAction = action, Event = eventId, IsSimpleButton = true,
                        IsNewsActionButton = true, IsOpenPanelAction = true, IsDisabled = disabled,
                        IsHeader = false, IsExitButton = false, IsContinueMatchFlowButton = false, IsPopupButton = false
                    } }
                }
            });

        string? OptionFor(JsonElement record) => Assert.Single(MessageNavigation.Read(record, 12, ["A"]));
        Assert.Equal("StartSetPiecesInduction", OptionFor(Record()));
        Assert.Null(OptionFor(Record(eventId: 0)));
        Assert.Null(OptionFor(Record(action: 155)));
        Assert.Null(OptionFor(Record(action: 156)));
        Assert.Null(OptionFor(Record(disabled: true)));
        Assert.Empty(MessageNavigation.Read(Record(responded: true), 12, ["A"]));
        Assert.Empty(MessageNavigation.Read(Record(required: false), 12, ["A"]));
        Assert.Empty(MessageNavigation.Read(Record(), 13, ["A"]));
        Assert.Empty(MessageNavigation.Read(Record(), 12, ["B"]));
    }

    [Fact]
    public void Only_the_original_set_pieces_landing_page_offers_start()
    {
        string[] panels = ["GameWorldBackground", "OverviewTitleBar", "PortalScreen", "OnThePitchSetPiecesTool"];
        const string step = "StartSetPiecesInduction";
        Assert.True(MessageNavigation.SetPiecesLanding(panels, 12, 12, step));
        Assert.False(MessageNavigation.SetPiecesLanding(panels, 13, 12, step));
        Assert.False(MessageNavigation.SetPiecesLanding(panels, 12, 12, "BeginSetPiecesWizard"));
        Assert.False(MessageNavigation.SetPiecesLanding([.. panels, "TutorialDialog"], 12, 12, step));
        Assert.False(MessageNavigation.SetPiecesLanding([.. panels, panels[^1]], 12, 12, step));
        Assert.False(MessageNavigation.SetPiecesLanding(panels[..3], 12, 12, step));
        const string name = "button-primary-trailing-icon-label";
        string[] events = ["EventToPluginContext"];
        string[] parents = ["Button", "StatesSetPieceWizardStart", "SetPieceWizard"];
        Assert.True(MessageNavigation.WizardStart(name, events, parents));
        Assert.False(MessageNavigation.WizardStart(name, events, ["Button", "Next", "SetPieceWizard"]));
        Assert.False(MessageNavigation.WizardStart(name, events, parents[..2]));
        Assert.False(MessageNavigation.WizardStart(name, [.. events, "Other"], parents));
        Assert.False(MessageNavigation.WizardStart("Other", events, parents));
    }

    [Fact]
    public void Tactics_card_requires_the_same_message_and_no_overlay()
    {
        string[] keys = ["GameWorldBackground", "PortalScreen", "PortalMessagesTool", "TacticsIntroductionDynamicCard"];
        Assert.True(MessageNavigation.TacticsCard(keys, 4, 4, "StartTacticsInduction"));
        Assert.False(MessageNavigation.TacticsCard(keys, 4, 5, "StartTacticsInduction"));
        Assert.False(MessageNavigation.TacticsCard(keys, 4, 4, "OpenMessage"));
        Assert.False(MessageNavigation.TacticsCard([.. keys, "Unknown"], 4, 4, "StartTacticsInduction"));
        Assert.False(MessageNavigation.TacticsCard([.. keys, "PortalMessagesTool"], 4, 4, "StartTacticsInduction"));
        Assert.False(MessageNavigation.MessagePanel(keys));
    }

    [Fact]
    public void Leaving_mail_requires_one_matching_selection_and_no_other_tool()
    {
        string[] keys = ["GameWorldBackground", "OverviewTitleBar", "PortalScreen", "PortalMessagesTool"];
        Assert.True(MessageNavigation.CanLeaveMessages(keys, [8], 8));
        Assert.False(MessageNavigation.CanLeaveMessages(keys, [7], 8));
        Assert.False(MessageNavigation.CanLeaveMessages(keys, [8, 8], 8));
        Assert.False(MessageNavigation.CanLeaveMessages(keys, [], 8));
        Assert.False(MessageNavigation.CanLeaveMessages(keys, [0], 0));
        Assert.False(MessageNavigation.CanLeaveMessages([.. keys, "OverviewTitleBar"], [8], 8));
        Assert.False(MessageNavigation.CanLeaveMessages([.. keys, "PortalMessagesTool"], [8], 8));
        Assert.False(MessageNavigation.CanLeaveMessages([.. keys, "Unknown"], [8], 8));
        Assert.False(MessageNavigation.CanLeaveMessages(keys[..3], [8], 8));
    }

    [Fact]
    public void Returning_from_the_planner_can_leave_just_the_card_on_the_portal()
    {
        string[] keys = ["GameWorldBackground", "PortalScreen", "TacticsIntroductionDynamicCard"];
        Assert.True(MessageNavigation.ReturnedCard(keys, 4, 4, "OpenTactics"));
        Assert.False(MessageNavigation.ReturnedCard(keys, 4, 5, "OpenTactics"));
        Assert.False(MessageNavigation.ReturnedCard(keys, 4, 4, "StartTacticsInduction"));
        Assert.False(MessageNavigation.ReturnedCard([.. keys, "Modal"], 4, 4, "OpenTactics"));
        Assert.False(MessageNavigation.ReturnedCard([.. keys, keys[2]], 4, 4, "OpenTactics"));
        Assert.False(MessageNavigation.ReturnedCard([.. keys, "PortalMessagesTool"], 4, 4, "OpenTactics"));
    }

    [Fact]
    public void The_tactics_tile_excludes_its_nested_buttons()
    {
        Assert.Equal("OpenTactics", MessageNavigation.CardButton("layout-tile-interaction-button", "OpenPanelEventContext", true));
        Assert.Null(MessageNavigation.CardButton("layout-tile-interaction-button", "OpenPanelEventContext", false));
        Assert.Null(MessageNavigation.CardButton("OpenCardButton", "OpenPanelEventContext", true));
        Assert.Null(MessageNavigation.CardButton("buttons-controls-pc-default", "Other", false));
        Assert.Equal("BackToMessage", MessageNavigation.CardButton("buttons-controls-pc-default", "PanelHistoryCloseEventContext", false));
    }

    [Theory]
    [InlineData(158, 1231635054, "StartTacticsInduction")]
    [InlineData(171, 0, "ViewClubVision")]
    [InlineData(108, 0, null)]
    [InlineData(158, 0, null)]
    [InlineData(-1, 27, null)]
    [InlineData(171, 27, null)]
    public void Both_identifiers_must_match(int action, int code, string? kind)
    {
        Assert.Equal(kind, MessageNavigation.Action(action, (uint)code));
    }

    [Theory]
    [InlineData("Example A")]
    [InlineData("示例按钮")]
    public void Only_a_complete_unchanged_required_action_is_available(string label)
    {
        JsonElement Record(bool disabled = false, bool answered = false, bool required = true) =>
            JsonSerializer.SerializeToElement(new
            {
                values = new Dictionary<string, object>
                {
                    ["UniqueId"] = 12, ["NewsHasResponded"] = answered, ["SpeakTo.Actions.HasRequiredAction"] = required,
                    ["SpeakTo.Actions.ActionsForButtonsList"] = new[]
                    {
                        new { ActionTitle = label, IsHeader = false, IsSimpleButton = true, IsDisabled = disabled,
                            IsOpenPanelAction = true, IsExitButton = false, IsPopupButton = false, IsNewsActionButton = true,
                            IsContinueMatchFlowButton = false, NewsAction = 158, Event = 1231635054 }
                    }
                }
            });
        Assert.Equal("StartTacticsInduction", Assert.Single(MessageNavigation.Read(Record(), 12, [label])));
        Assert.Null(Assert.Single(MessageNavigation.Read(Record(disabled: true), 12, [label])));
        Assert.Empty(MessageNavigation.Read(Record(), 13, [label]));
        Assert.Empty(MessageNavigation.Read(Record(), 12, ["Changed"]));
        Assert.Empty(MessageNavigation.Read(Record(), 12, [label, label]));
        Assert.Empty(MessageNavigation.Read(Record(answered: true), 12, [label]));
        Assert.Empty(MessageNavigation.Read(Record(required: false), 12, [label]));
    }

    [Fact]
    public void Inspection_is_read_only_and_does_not_accept_other_controls()
    {
        var read = new UiRequest("message", MessageId: 42);
        Assert.Null(read.Invalid());
        Assert.NotNull((read with { Apply = true }).Invalid());
        Assert.NotNull((read with { Id = Option }).Invalid());
        Assert.NotNull((read with { MessageId = null }).Invalid());
        Assert.NotNull((read with { Name = "Example" }).Invalid());
        Assert.NotNull((read with { Op = "screen" }).Invalid());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Both_preview_and_apply_need_a_message_and_a_ticket(bool apply)
    {
        var request = new UiRequest("openMessage", Option, apply, DialogId: Screen, MessageId: 42);
        Assert.Null(request.Invalid());
        Assert.NotNull((request with { MessageId = 0 }).Invalid());
        Assert.NotNull((request with { MessageId = -1 }).Invalid());
        Assert.NotNull((request with { Id = null }).Invalid());
        Assert.NotNull((request with { DialogId = null }).Invalid());
        Assert.NotNull((request with { IncludeMenu = true }).Invalid());
        Assert.NotNull((request with { SaveStep = "SetSaveName" }).Invalid());
        Assert.NotNull((request with { Op = "answer" }).Invalid());
    }
}
