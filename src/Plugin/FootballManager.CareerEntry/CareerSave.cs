using System.Text.Json;
using FM.UI;
using Il2CppInterop.Runtime;
using SI.Bindable;
using SI.UI;
using UnityEngine.UIElements;

namespace FootballManager.CareerEntry;

// Track one world on the Unity thread. Losing the world or switching files revokes the grant.
internal static class CareerSave
{
    private static bool setupSeen;
    private static IntPtr world;
    private static string? requested;
    private static string? source;
    private static bool fromCopy;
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
            if (fromCopy && CareerSession.MatchesExport(session, source, requested))
            {
                completed = StableFile(requested);
                return completed ? "exported" : "saving";
            }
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
        setupSeen = completed = fromCopy = false;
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

    public static string Run(UiRequest request, JsonElement session, IntPtr background, UiHandles handles,
        VisualElement? browser)
    {
        var name = request.Value!;
        var path = FileFor(name);
        if (!UiRequest.ValidSaveName(name) || background == IntPtr.Zero || !Directory.Exists(Games) ||
            File.Exists(path) || Directory.Exists(path) ||
            string.Equals(session.GetProperty("investigationSave").GetString(), name, StringComparison.OrdinalIgnoreCase))
        {
            return UiControls.Error("Expected an unused, non-reserved local save name.");
        }

        // FM opens this browser itself on first entry. On later saves request
        // the same browser using the menu command. Each apply performs one step.
        var kind = "OpenSaveBrowser";
        Action action;
        if (browser == null)
        {
            // Unlike SaveGame, SaveGameAs always constructs a panel. The callback
            // runs later, outside our exception boundary, so never pass a null reference.
            var module = GlobalGameModule.Instance;
            var panel = module == null ? null : module.m_saveGamePanel;
            if (panel == null || !panel.RuntimeKeyIsValid())
            {
                return UiControls.Error("FM has no valid Save As panel. No menu command sent.");
            }
            action = () => GlobalGameModule.ExecuteMenuAction(FMMenuOptionEvent.FMMenuOption.SaveGameAs, panel);
        }
        else
        {
            var nodes = UiDialogs.Descendants(browser).Where(UiControls.Visible).ToList();
            var destinations = nodes.Where(x => x.name == "dropdown-base-regular-row-template-trailing-icon" &&
                x.TryCast<SIDropdown>() != null).ToArray();
            var edits = nodes.Where(x => x.name == "EditBox" && x.TryCast<BindableTextEditBox>() != null).ToArray();
            if (destinations.Length != 1 || edits.Length != 1)
            {
                return UiControls.Error("Check the file browser's location and filename controls.");
            }
            var location = destinations[0].Cast<SIDropdown>();
            var field = edits[0].Cast<BindableTextEditBox>();
            if (!location.enabledInHierarchy || !UiControls.Reachable(location) ||
                location.ChoicesPending || location.IsOpen || location.ChoicesCount != 2 ||
                !field.enabledInHierarchy || !UiControls.Reachable(field) || field.IsPassword || field.KeyboardSecure)
            {
                return UiControls.Error("Local save controls are not ready.");
            }
            var inputs = UiDialogs.Descendants(field).Where(x => x.TryCast<TextField>() != null).ToArray();
            if (inputs.Length != 1 || inputs[0].Cast<TextField>().isPasswordField)
            {
                return UiControls.Error("Cannot verify the filename.");
            }
            var current = inputs[0].Cast<TextField>().value;
            // The local destination has index zero. Check the cloud panel too, since
            // the dropdown and its contents can refresh in different frames.
            var cloud = nodes.Any(x => x.name == "cloud-space" || x.ClassListContains("game-concepts-cloud_small"));
            kind = CareerSession.SaveStep(location.SelectedIndex, cloud, current, name);
            if (kind == "SelectLocal")
            {
                action = () => location.TriggerSelectionEvent(0);
            }
            else if (kind == "SetSaveName")
            {
                if (UiActions.Prepare(field, "edit", new UiRequest("input", Value: name), out var edit) is { } error)
                {
                    return UiControls.Error(error);
                }
                action = edit!;
            }
            else if (kind == "SaveGameAs")
            {
                var buttons = nodes.Where(x => x.name == "button-primary-leading-icon-label" &&
                    x.ClassListContains("buttons-button-primary-default") && x.TryCast<SIButton>() != null &&
                    x.enabledInHierarchy && UiControls.Reachable(x)).ToArray();
                if (buttons.Length != 1)
                {
                    return UiControls.Error("Expected one enabled Save button.");
                }
                action = () => buttons[0].Cast<SIButton>().SimulateButtonClick();
            }
            else
            {
                return UiControls.Error("Wait for the local destination to settle.");
            }
        }
        var display = name + ".fm";
        if (!request.Apply)
        {
            return JsonSerializer.Serialize(new { ok = true, preview = true, kind, path = display });
        }
        if (request.SaveStep != kind || File.Exists(path) || Directory.Exists(path))
        {
            return UiControls.Error("The save step or file changed. Inspect again.");
        }
        if (kind == "SaveGameAs")
        {
            source = session.GetProperty("loadedSave").GetString();
            fromCopy = CareerSession.IsTestCopy(session);
            requested = name;
            observation = new SaveObservation();
            completed = false;
            world = background;
        }
        UiDialogs.Invalidate();
        handles.Invalidate();
        action();
        return JsonSerializer.Serialize(new { ok = true, dispatched = true, kind, path = display });
    }
}
