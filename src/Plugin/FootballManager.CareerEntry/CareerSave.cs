using System.Text.Json;
using FM.UI;
using SI.Bindable.Reference.Core;
using SI.Core;

namespace FootballManager.CareerEntry;

// Track one world on the Unity thread. Losing the world or switching files revokes the grant.
internal static class CareerSave
{
    private static bool setupSeen;
    private static IntPtr world;
    private static string? requested;
    private static string? source;
    private static bool completed;
    private static SaveObservation observation = new();
    private static readonly string Games = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Sports Interactive", "Football Manager 27", "games");

    public static void ObserveSetup() => setupSeen = true;

    public static string Scope(JsonElement session, IntPtr background, bool setup)
    {
        if (setup)
        {
            return "setup";
        }
        var copy = CareerSession.IsTestCopy(session);
        var fresh = CareerSession.MayUseSetup(session, setupSeen && CareerButton.OpenedHere, background != IntPtr.Zero);
        if (world == IntPtr.Zero && fresh)
        {
            world = background;
        }
        if (world != IntPtr.Zero && world != background)
        {
            Forget();
        }
        if (requested != null)
        {
            if (CareerSession.IsNamedWorld(session, requested))
            {
                completed = StableFile(requested);
                return completed ? "saved" : "saving";
            }
            if (!completed && (fresh || CareerSession.IsNamedWorld(session, source)))
            {
                return "saving";
            }
            Forget();
        }
        if (CareerSession.IsIdle(session))
        {
            setupSeen = false;
            return "idle";
        }
        return copy ? "investigation" : fresh && background == world ? "new" : "protected";
    }

    private static void Forget()
    {
        requested = source = null;
        world = IntPtr.Zero;
        setupSeen = completed = false;
    }

    private static string FileFor(string name) => Path.Combine(Games, name + ".fm");

    private static bool StableFile(string name)
    {
        try
        {
            var path = FileFor(name);
            var timestamp = File.GetLastWriteTimeUtc(path).Ticks;
            using var file = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None);
            return observation.Ready(file.Length, timestamp, Environment.TickCount64, true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return observation.Ready(0, 0, Environment.TickCount64, false);
        }
    }

    private static long Size()
    {
        if (requested == null)
        {
            return 0;
        }
        var file = new FileInfo(FileFor(requested));
        return file.Exists ? file.Length : 0;
    }

    public static object Status() => new { requested, bytes = Size(), completed };

    public static string Run(UiRequest request, JsonElement session, IntPtr background, UiHandles handles)
    {
        var name = request.Value!;
        var path = FileFor(name);
        if (!UiRequest.ValidSaveName(name) || background == IntPtr.Zero || !Directory.Exists(Games) ||
            File.Exists(path) || Directory.Exists(path) ||
            string.Equals(session.GetProperty("investigationSave").GetString(), name, StringComparison.OrdinalIgnoreCase))
        {
            return UiControls.Error("Expected an unused, non-reserved local save name.");
        }

        // Use FM's own property keys, never translate the field names or send a desktop shortcut.
        var fields = new Dictionary<string, uint>();
        foreach (var entry in PropertyIdentifierSet.Instance.m_idToInfo)
        {
            var key = entry.Value.Name;
            if (key is "SelectedFileName" or "SelectedFolderName" or "SelectedFileType" or "SelectedSaveMethod" or "SelectedLoadScope")
            {
                fields.Add(key, entry.Key);
            }
        }
        if (fields.Count != 5)
        {
            return UiControls.Error("Save record fields unavailable.");
        }
        var display = name + ".fm";
        if (!request.Apply)
        {
            return JsonSerializer.Serialize(new { ok = true, preview = true, kind = "SaveGameAs", path = display });
        }
        var record = new Record();
        record.Add(fields["SelectedFileName"], TypedValue.Create(name));
        record.Add(fields["SelectedFolderName"], TypedValue.Create(""));
        record.Add(fields["SelectedFileType"], TypedValue.Create(".fm"));
        record.Add(fields["SelectedSaveMethod"], TypedValue.Create(0));
        record.Add(fields["SelectedLoadScope"], TypedValue.Create(0));
        if (File.Exists(path) || Directory.Exists(path))
        {
            return UiControls.Error("A local save appeared during preparation.");
        }
        source = session.GetProperty("loadedSave").GetString();
        requested = name;
        observation = new SaveObservation();
        completed = false;
        world = background;
        UiDialogs.Invalidate();
        handles.Invalidate();
        SaveGameHandlerModule.DoSaveGame(record);
        return JsonSerializer.Serialize(new { ok = true, dispatched = true, path = display });
    }
}
