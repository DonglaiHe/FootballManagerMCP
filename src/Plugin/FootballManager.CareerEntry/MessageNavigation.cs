using System.Text.Json;

namespace FootballManager.CareerEntry;

internal static class MessageNavigation
{
    public static bool MessagePanel(string[] panels) =>
        panels.Count(x => x == "PortalMessagesTool") == 1 &&
        CareerSession.PortalOnly(panels.Where(x => x != "PortalMessagesTool").ToArray());

    public static bool CanLeaveMessages(string[] panels, IReadOnlyList<int> active, int requested) =>
        requested > 0 && active.Count == 1 && active[0] == requested &&
        panels.Count(x => x == "OverviewTitleBar") == 1 && MessagePanel(panels);

    public static bool SetPiecesLanding(string[] panels, int opened, int requested, string? step) =>
        step == "StartSetPiecesInduction" && SetPiecesPanel(panels, opened, requested);

    private static bool SetPiecesPanel(string[] panels, int opened, int requested) =>
        requested > 0 && opened == requested &&
        panels.Count(x => x == "OnThePitchSetPiecesTool") == 1 &&
        panels.Count(x => x == "OverviewTitleBar") == 1 &&
        CareerSession.PortalOnly(panels.Where(x => x != "OnThePitchSetPiecesTool").ToArray());

    public static bool CanLeaveSetPieces(string[] panels, int opened, int requested, string? step,
        JsonElement record, bool wizardVisible, int editors) =>
        step == "BeginSetPiecesWizard" && !wizardVisible && editors == 1 &&
        SetPiecesPanel(panels, opened, requested) && record.ValueKind == JsonValueKind.Object &&
        !record.TryGetProperty("pending", out _) && !record.TryGetProperty("errors", out _) &&
        record.TryGetProperty("values", out var values) && values.ValueKind == JsonValueKind.Object &&
        values.TryGetProperty("UniqueId", out var id) && id.ValueKind == JsonValueKind.Number &&
        id.TryGetInt32(out var value) && value == requested && Flag(values, "NewsHasResponded", true) &&
        Flag(values, "SpeakTo.Actions.HasRequiredAction", false);

    public static bool WizardStart(string name, IReadOnlyList<string> events, IReadOnlyList<string> ancestors) =>
        name == "button-primary-trailing-icon-label" && events.Count == 1 && events[0] == "EventToPluginContext" &&
        ancestors.Count(x => x == "StatesSetPieceWizardStart") == 1 &&
        ancestors.Count(x => x == "SetPieceWizard") == 1;

    public static bool TacticsCard(string[] panels, int opened, int requested, string? step) =>
        opened == requested && requested > 0 && step == "StartTacticsInduction" &&
        panels.Count(x => x == "TacticsIntroductionDynamicCard") == 1 &&
        MessagePanel(panels.Where(x => x != "TacticsIntroductionDynamicCard").ToArray());

    // After leaving the planner FM can remove the message panel but leave its card on the portal.
    public static bool ReturnedCard(string[] panels, int opened, int requested, string? step) =>
        opened == requested && requested > 0 && step == "OpenTactics" &&
        panels.Count(x => x == "TacticsIntroductionDynamicCard") == 1 &&
        CareerSession.PortalOnly(panels.Where(x => x != "TacticsIntroductionDynamicCard").ToArray());

    public static string? CardButton(string name, string eventType, bool tacticsTile) =>
        (name, eventType, tacticsTile) switch
        {
            ("layout-tile-interaction-button", "OpenPanelEventContext", true) => "OpenTactics",
            ("buttons-controls-pc-default", "PanelHistoryCloseEventContext", false) => "BackToMessage",
            _ => null
        };

    private const string Buttons = "SpeakTo.Actions.ActionsForButtonsList";

    public static string Query(int id) =>
        $"get?root=Human&base=HumanPortalFilteredMessages%5BUniqueId%3D{id}%5D&ctx=PortalMessagesTab:0" +
        $"&ctx=StringType:%27%27&contexts=true&props=UniqueId,NewsHasResponded,SpeakTo.Actions.HasRequiredAction,{Buttons}";

    private static bool Flag(JsonElement button, string key, bool value) =>
        button.TryGetProperty(key, out var field) &&
        field.ValueKind == (value ? JsonValueKind.True : JsonValueKind.False);

    public static string?[] Read(JsonElement record, int id, IReadOnlyList<string> labels)
    {
        if (record.ValueKind != JsonValueKind.Object || record.TryGetProperty("pending", out _) ||
            record.TryGetProperty("errors", out _) || !record.TryGetProperty("values", out var values) ||
            !values.TryGetProperty("UniqueId", out var item) || item.GetInt32() != id ||
            !Flag(values, "NewsHasResponded", false) ||
            !values.TryGetProperty(Buttons, out var buttons) || buttons.ValueKind != JsonValueKind.Array ||
            buttons.GetArrayLength() != labels.Count || labels.Distinct(StringComparer.Ordinal).Count() != labels.Count)
        {
            return [];
        }
        var result = new string?[labels.Count];
        var required = Flag(values, "SpeakTo.Actions.HasRequiredAction", true);
        if (!required && !(labels.Count == 1 && Flag(values, "SpeakTo.Actions.HasRequiredAction", false) &&
            Conversation(buttons[0], id, false) != null))
        {
            return [];
        }
        for (var i = 0; i < labels.Count; ++i)
        {
            // The wrapped action bar lays out the bridge's last action first.
            // Refuse a partial, reordered or stale bar. Labels are opaque.
            // Only native action and event IDs select a command.
            var button = buttons[labels.Count - 1 - i];
            if (!button.TryGetProperty("ActionTitle", out var title) || string.IsNullOrWhiteSpace(labels[i]) ||
                !string.Equals(title.GetString(), labels[i], StringComparison.Ordinal))
            {
                return [];
            }
            if (Flag(button, "IsSimpleButton", true) && Flag(button, "IsNewsActionButton", true) &&
                Flag(button, "IsOpenPanelAction", required) && Flag(button, "IsDisabled", false) &&
                Flag(button, "IsHeader", false) && Flag(button, "IsExitButton", false) &&
                Flag(button, "IsContinueMatchFlowButton", false) && Flag(button, "IsPopupButton", false) &&
                button.TryGetProperty("NewsAction", out var action) && button.TryGetProperty("Event", out var code))
            {
                result[i] = Conversation(button, id, required) ?? (required ? Action(action.GetInt32(), code.GetUInt32()) : null);
            }
        }
        return result;
    }

    // Action 33 is shared by conversations. Only the manager's introduction
    // is in scope. A press invitation carries the originating message ID.
    internal static string? Conversation(JsonElement button, int id, bool required)
    {
        if (id <= 0 || button.ValueKind != JsonValueKind.Object ||
            !button.TryGetProperty("NewsAction", out var action) || action.ValueKind != JsonValueKind.Number ||
            !action.TryGetInt32(out var code) || code != (required ? 15 : 33) ||
            !button.TryGetProperty("Event", out var evt) || evt.ValueKind != JsonValueKind.Number ||
            !evt.TryGetInt32(out var eventId) || eventId != 0 ||
            !button.TryGetProperty("ActionDataReferences", out var data) || data.ValueKind != JsonValueKind.Array)
        {
            return null;
        }
        var parameters = data.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Object &&
            x.TryGetProperty("NewsItemActionParameter", out var key) && key.ValueKind == JsonValueKind.Number &&
            key.TryGetInt32(out var index) && index == 0).ToArray();
        if (parameters.Length != 1 || !parameters[0].TryGetProperty("NewsItemActionDataReference", out var reference))
        {
            return null;
        }
        if (required)
        {
            return reference.ValueKind == JsonValueKind.Number && reference.TryGetInt32(out var message) &&
                message == id ? "AttendPressConference" : null;
        }
        return reference.ValueKind == JsonValueKind.Object && Flag(reference, "ConversationHumanInstigated", true) &&
            reference.TryGetProperty("ConversationInteractionTopic", out var topic) && topic.ValueKind == JsonValueKind.Number &&
            topic.TryGetInt32(out var number) && number == 9043 ? "IntroduceToTeam" : null;
    }

    // FM 27.2.1. Use the pair, not the event alone. Negotiation also has event zero.
    public static string? Action(int newsAction, uint eventId) => (newsAction, eventId) switch
    {
        (171, 0) => "ViewClubVision",
        (141, 1231635054) => "StartSetPiecesInduction",
        (158, 1231635054) => "StartTacticsInduction",
        (154, 1231635054) => "StartResponsibilitiesInduction",
        (153, 1231635054) => "StartTeamInduction",
        _ => null
    };
}
