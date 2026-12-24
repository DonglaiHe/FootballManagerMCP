using System.Text.Json;

namespace FootballManager.CareerEntry;

internal static class CareerSession
{
    public static bool IsIdle(JsonElement session)
    {
        return session.ValueKind == JsonValueKind.Object &&
               session.TryGetProperty("loaded", out var loaded) && loaded.ValueKind == JsonValueKind.False &&
               session.TryGetProperty("loading", out var loading) && loading.ValueKind == JsonValueKind.False &&
               session.TryGetProperty("warning", out var warning) && warning.ValueKind == JsonValueKind.Null;
    }
}
