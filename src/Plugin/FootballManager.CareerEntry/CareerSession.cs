using System.Text.Json;

namespace FootballManager.CareerEntry;

internal static class CareerSession
{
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
