using System.Text.Json;

namespace FootballManager.CareerEntry;

internal static class CareerSession
{
    public static bool CanReturnToOverview(string[] panels) =>
        panels.Count(x => x == "OverviewTitleBar") == 1 &&
        panels.Count(x => x is "CompetitionsOverviewTool" or "NewsTransfersHubSite" or "PortalMessagesTool") == 1 &&
        PortalOnly(panels.Where(x => x is not ("CompetitionsOverviewTool" or "NewsTransfersHubSite" or "PortalMessagesTool")).ToArray());

    public static bool PlannerOnly(string[] panels) =>
        panels.Count(x => x == "GameWorldBackground") == 1 &&
        panels.Count(x => x == "TacticalPlannerTool") == 1 &&
        panels.Count(x => x == "OverviewTitleBar") == 1 &&
        panels.All(x => x is "GameWorldBackground" or "TacticalPlannerTool" or "OverviewTitleBar" or "Watermark" or "GameVersion");

    public static bool SaveBrowserOnly(string[] panels) =>
        panels.Count(x => x == "SaveGameBrowser") == 1 &&
        PortalOnly(panels.Where(x => x != "SaveGameBrowser").ToArray());

    public static string SaveStep(int location, bool cloud, string? current, string name) =>
        (location, cloud) switch
        {
            (1, true) => "SelectLocal",
            (0, false) when current == name => "SaveGameAs",
            (0, false) => "SetSaveName",
            _ => "Wait"
        };

    public static bool IsAppearanceBack(string name, string? parent, string? container) =>
        name == "buttons-button-base-default" && parent == "reset-changes-button" && container == "save-reset-buttons";

    public static bool IsWelcome(string scope, string[] panels) =>
        scope == "new" && panels.Count(x => x == "GameCreationLoadingScreen") == 1 &&
        panels.Count(x => x == "GameWorldBackground") == 1 &&
        panels.All(x => x is "GameCreationLoadingScreen" or "GameWorldBackground" or "OverviewTitleBar"
            or "PortalScreen" or "Watermark" or "GameVersion");

    // The standalone editor replaces the whole setup background. Only expose its
    // Back button on this exact layout, never the general editor write permission.
    public static bool CanReturnFromAppearance(JsonElement session, bool openedHere, string[] panels)
    {
        return MayUseSetup(session, openedHere, panels.Count(x => x == "ManagerCreationScreen") == 1) &&
               panels.Contains("IntroPanelBackground") &&
               panels.All(x => x is "IntroPanelBackground" or "ManagerCreationScreen" or "Watermark"
                   or "GameVersion" or "ManagerCreationCloseConfirmWindow");
    }

    public static bool KeepManagerEditor(bool requested, bool selecting, bool idle) =>
        requested && !selecting && !idle;

    public static bool IsManagerStart(bool selecting, string name) =>
        selecting && name == "button-primary-trailing-icon-label";

    public static bool IsSetupDialog(string name) => name is "ManagerCreationCloseConfirmWindow"
        or "GameCreationCancelConfirmWindow" or "GameCreationAdvancedSetupConfirmWindow"
        or "GameCreationLoadDataBaseDialogScreen" or "AddNationsModal";

    public static string? Blocker(string scope, string[] panels, bool portal)
    {
        if (panels.Any(x => x is "ApplicationProgressPanel" or "LoadingScreen"))
        {
            return "progress";
        }
        if (scope is "protected" or "saving")
        {
            return scope;
        }
        if (IsWelcome(scope, panels) || panels.Any(x => IsSetupDialog(x) || x is "GenericModalDialog" or "TutorialDialog"))
        {
            return "dialog";
        }
        return !portal && scope is "new" or "saved" or "investigation" ? "outsidePortal" : null;
    }

    public static bool IsNamedWorld(JsonElement session, string? expected)
    {
        return MatchesFile(session, expected) &&
               session.TryGetProperty("warning", out var warning) && warning.ValueKind == JsonValueKind.Null;
    }

    // Bridge 0.13.1 keeps comparing the active file to the original /load target
    // after a successful Save As. Recognize only that specific bridge diagnostic,
    // never localized FM text. A changed bridge protocol must fail closed.
    public static bool MatchesExport(JsonElement session, string? source, string destination)
    {
        if (string.IsNullOrEmpty(source) || source == destination || !MatchesFile(session, destination))
        {
            return false;
        }
        var diagnostic = $"The game opened {destination}, not the investigation copy /load asked for. It's the " +
            "user's own save: write nothing, and leave quitting or playing it to whoever watches.";
        return session.TryGetProperty("warning", out var warning) && warning.ValueKind == JsonValueKind.String &&
               warning.GetString() == diagnostic &&
               session.TryGetProperty("isInvestigationSave", out var copy) && copy.ValueKind == JsonValueKind.False &&
               session.TryGetProperty("preferencesKept", out var kept) && kept.ValueKind == JsonValueKind.True &&
               session.TryGetProperty("investigationSave", out var original) && original.ValueKind == JsonValueKind.String &&
               original.GetString() == source &&
               session.TryGetProperty("investigationSaveFile", out var file) && file.ValueKind == JsonValueKind.String &&
               Path.GetFileName(file.GetString()) == source + ".fm";
    }

    private static bool MatchesFile(JsonElement session, string? expected)
    {
        return !string.IsNullOrEmpty(expected) && session.ValueKind == JsonValueKind.Object &&
               session.TryGetProperty("loaded", out var loaded) && loaded.ValueKind == JsonValueKind.True &&
               session.TryGetProperty("loading", out var loading) && loading.ValueKind == JsonValueKind.False &&
               session.TryGetProperty("loadedSave", out var file) && file.ValueKind == JsonValueKind.String &&
               file.GetString() == expected &&
               session.TryGetProperty("mostRecentSave", out var last) && last.ValueKind == JsonValueKind.String &&
               last.GetString() == expected;
    }

    public static bool CanSaveAs(string scope, bool portal) =>
        portal && scope is "new" or "investigation" or "saved";

    public static bool PortalOnly(string[] panels) =>
        panels.Count(x => x == "PortalScreen") == 1 && panels.Count(x => x == "GameWorldBackground") == 1 &&
        panels.All(x => x is "GameWorldBackground" or "OverviewTitleBar" or "PortalScreen" or "Watermark" or "GameVersion");

    // The standalone manager editor replaces the game creation background entirely.
    public static bool IsSetupPanel(string? name, bool requestedEditor) =>
        name == "GameCreationBackground" || (requestedEditor && name == "ManagerCreationScreen");

    // FM creates a Human record as soon as the setup database is ready.
    // This is not permission to edit any nameless game. Require the setup UI as well.
    public static bool MayUseSetup(JsonElement session, bool openedHere, bool creationPanel)
    {
        return openedHere && creationPanel && session.ValueKind == JsonValueKind.Object &&
               session.TryGetProperty("loaded", out var loaded) && loaded.ValueKind == JsonValueKind.True &&
               session.TryGetProperty("loading", out var loading) && loading.ValueKind == JsonValueKind.False &&
               session.TryGetProperty("warning", out var warning) && warning.ValueKind == JsonValueKind.Null &&
               session.TryGetProperty("loadedSave", out var save) && save.ValueKind == JsonValueKind.Null &&
               session.TryGetProperty("mostRecentSave", out var last) && last.ValueKind == JsonValueKind.Null;
    }

    public static bool IsIdle(JsonElement session)
    {
        return session.ValueKind == JsonValueKind.Object &&
               session.TryGetProperty("loaded", out var loaded) && loaded.ValueKind == JsonValueKind.False &&
               session.TryGetProperty("loading", out var loading) && loading.ValueKind == JsonValueKind.False &&
               session.TryGetProperty("warning", out var warning) && warning.ValueKind == JsonValueKind.Null;
    }

    public static bool IsTestCopy(JsonElement session)
    {
        return session.ValueKind == JsonValueKind.Object &&
               session.TryGetProperty("loaded", out var loaded) && loaded.ValueKind == JsonValueKind.True &&
               session.TryGetProperty("loading", out var loading) && loading.ValueKind == JsonValueKind.False &&
               session.TryGetProperty("warning", out var warning) && warning.ValueKind == JsonValueKind.Null &&
               session.TryGetProperty("isInvestigationSave", out var test) && test.ValueKind == JsonValueKind.True &&
               session.TryGetProperty("preferencesKept", out var kept) && kept.ValueKind == JsonValueKind.True &&
               session.TryGetProperty("investigationSave", out var expected) && expected.ValueKind == JsonValueKind.String &&
               !string.IsNullOrWhiteSpace(expected.GetString()) &&
               session.TryGetProperty("loadedSave", out var save) && save.ValueKind == JsonValueKind.String &&
               save.GetString() == expected.GetString() &&
               session.TryGetProperty("investigationSaveFile", out var file) && file.ValueKind == JsonValueKind.String &&
               Path.GetFileName(file.GetString()) == expected.GetString() + ".fm";
    }
}
