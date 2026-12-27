using System.Text.Json;
using FM.UI;
using FMMenuOption = FM.UI.FMMenuOptionEvent.FMMenuOption;
using Il2CppInterop.Runtime;
using SI.Bindable;
using UnityEngine.UIElements;

namespace FootballManager.CareerEntry;

internal static class UiDialogs
{
    private static DialogTicket? ticket;
    private static long exitDeadline;

    public static void Invalidate() => ticket = null;

    private static SIButton? OverviewTab(VisualElement bar)
    {
        var lists = Descendants(bar).Where(x => x.name == "SecondaryTabsList" && UiControls.Visible(x)).ToArray();
        if (lists.Length != 1 || lists[0].TryCast<StreamedObjectList>() is not { } list)
        {
            return null;
        }
        var candidates = Descendants(lists[0]).Where(x => x.parent?.name == "ButtonOrDropdownSwitch" &&
            x.ClassListContains("secondary-navigation-padding-box") && x.enabledInHierarchy &&
            UiControls.Visible(x) && UiControls.Reachable(x) && x.TryCast<SIButton>() != null &&
            list.ListElement?.FindActiveItemContaining(x)?.Index == 0 &&
            Labels(Descendants(x)).Select(t => t.Replace("\u200b", "")).SequenceEqual(["概要"])).ToArray();
        return candidates.Length == 1 ? candidates[0].Cast<SIButton>() : null;
    }

    public static SIButton? BackButton(IEnumerable<VisualElement> panels)
    {
        var bars = panels.Where(x => x.name == "OverviewTitleBar").ToArray();
        if (bars.Length != 1)
        {
            return null;
        }
        var buttons = Descendants(bars[0]).Where(x => x.name == "BackButton" &&
            x.ClassListContains("ios-back-button") && x.enabledInHierarchy && UiControls.Visible(x) &&
            UiControls.Reachable(x) && x.TryCast<SIButton>() != null).ToArray();
        return buttons.Length == 1 ? buttons[0].Cast<SIButton>() : null;
    }

    public static string Run(IEnumerable<VisualElement?> roots, UiRequest request, JsonElement session, bool setup,
        UiHandles controls, JsonElement message)
    {
        var read = request.Op == "dialog";
        var menuRequested = read ? request.IncludeMenu : ticket?.Menu == true;
        if (read)
        {
            Invalidate();
        }
        var panels = roots.Where(x => x != null).SelectMany(x => Panels(x!)).ToList();
        var keys = panels.Select(x => x.name).ToArray();
        var appearance = CareerSession.CanReturnFromAppearance(session, CareerButton.OpenedHere, keys);
        var background = panels.Where(x => x.name == "GameWorldBackground").ToArray();
        var world = background.Length == 1 ? background[0].Pointer : IntPtr.Zero;
        var scope = CareerSave.Scope(session, world, setup);
        var welcome = CareerSession.IsWelcome(scope, keys);
        var copy = scope == "investigation";
        var portal = CareerSession.PortalOnly(keys) &&
            panels.Any(x => x.name == "PortalScreen" && UiControls.Reachable(x));
        var browser = CareerSession.SaveBrowserOnly(keys) ? panels.Single(x => x.name == "SaveGameBrowser") : null;
        var canSave = CareerSession.CanSaveAs(scope, portal || browser != null);
        if (request.Op is "tacticSetup" or "selectTactic")
        {
            return TacticSetup.Run(request, session, panels, copy, controls);
        }
        if (request.Apply)
        {
            TacticSetup.Invalidate();
        }
        if (request.Op is "message" or "openMessage")
        {
            return MessageScreen.Run(request, session, panels, copy, portal, controls, message);
        }
        if (request.Apply)
        {
            MessageScreen.Invalidate();
        }
        if (request.Op == "saveAs")
        {
            return canSave ? CareerSave.Run(request, session, world, controls, browser) :
                UiControls.Error("Save As requires a clear portal or save browser on a verified career.");
        }
        if (request.Op == "screen")
        {
            var dialogs = keys.Where(x => IsDialog(x) || (welcome && x == "GameCreationLoadingScreen")).ToArray();
            var actions = new List<string> { "ui_inspect" };
            if (dialogs.Length > 0 || appearance || (copy && CareerSession.CanReturnToOverview(keys)) ||
                (portal && scope is "saved" or "investigation" or "exported"))
            {
                actions.Add("get_dialog");
            }
            if (canSave)
            {
                actions.Add("save_game_as");
            }
            var blocker = canSave && browser != null ? null : CareerSession.Blocker(scope, keys, portal);
            if (blocker == null && scope == "idle" && keys.Contains("MainMenu") && !CareerButton.OpenedHere)
            {
                actions.Add("open_club_career_wizard");
            }
            return JsonSerializer.Serialize(new
            {
                ok = true, scope, panels = keys, dialogs, blocker, actions, portal, save = CareerSave.Status(),
                loadedSave = session.GetProperty("loadedSave"),
                investigationAvailable = session.GetProperty("investigationSaveFile").ValueKind == JsonValueKind.String
            });
        }
        var options = new List<(string Name, string Label, Action Fire)>();
        var texts = new List<string>();
        var stamp = new HashCode();
        stamp.Add(session.GetRawText());
        string? panelName = null;
        var menu = false;
        var allowed = false;
        foreach (var panel in panels)
        {
            var firstDay = welcome && panel.name == "GameCreationLoadingScreen";
            if (!firstDay && !IsDialog(panel.name))
            {
                continue;
            }
            var children = Descendants(panel).Where(UiControls.Visible).ToList();
            // Both the ribbon and the welcome card have a continue-button. Never
            // send a global Continue event, which can advance the simulation.
            var buttons = children.Where(x => (!firstDay || x.name == "continue-button") &&
                x.TryCast<SIButton>() != null &&
                x.enabledInHierarchy && UiControls.Reachable(x)).ToList();
            if (firstDay && buttons.Count != 1)
            {
                return Refuse("Wait for a unique, reachable career welcome button.");
            }
            if (buttons.Count == 0)
            {
                continue;
            }
            if (panelName != null)
            {
                return Refuse("Multiple dialogs are reachable.");
            }
            panelName = panel.name;
            var exportExit = scope == "exported" && panelName == "GenericModalDialog" &&
                Environment.TickCount64 < exitDeadline && keys.Count(x => x == panelName) == 1 &&
                CareerSession.PortalOnly(keys.Where(x => x != panelName).ToArray()) &&
                buttons.Select(x => x.name).OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(
                    new[] { "buttons-button-primary-default", "buttons-button-secondary-default" });
            allowed = exportExit || setup || CareerSession.IsIdle(session) ||
                (appearance && panelName == "ManagerCreationCloseConfirmWindow") ||
                (scope is "saved" or "investigation" && panelName is "GenericModalDialog" or "TutorialDialog") ||
                (scope == "new" && !CareerSession.IsSetupDialog(panelName));
            stamp.Add(UiControls.Identity(panel, null));
            texts.AddRange(Labels(children).Take(24));
            foreach (var button in buttons)
            {
                stamp.Add(button.Pointer);
                var label = string.Join(" ", Labels(Descendants(button)));
                options.Add((button.name, label, () => button.Cast<SIButton>().SimulateButtonClick()));
            }
        }

        if (panelName == null && menuRequested && appearance && !keys.Contains("ManagerCreationCloseConfirmWindow"))
        {
            var editor = panels.Single(x => x.name == "ManagerCreationScreen");
            var back = Descendants(editor).Where(x => CareerSession.IsAppearanceBack(x.name, x.parent?.name, x.parent?.parent?.name) &&
                x.TryCast<SIButton>() != null && UiControls.Visible(x) && x.enabledInHierarchy &&
                UiControls.Reachable(x)).ToArray();
            if (back.Length != 1)
            {
                return Refuse("No unique manager editor back action.");
            }
            menu = allowed = true;
            panelName = "ManagerAppearanceMenu";
            stamp.Add(UiControls.Identity(back[0], null));
            options.Add(("Back", "Return from manager appearance", () =>
                back[0].Cast<SIButton>().SimulateButtonClick()));
        }

        if (panelName == null && menuRequested && copy && CareerSession.CanReturnToOverview(keys) &&
            OverviewTab(panels.Single(x => x.name == "OverviewTitleBar")) is { } overview)
        {
            menu = allowed = true;
            panelName = "PortalNavigation";
            foreach (var p in panels)
            {
                stamp.Add(p.name);
                stamp.Add(p.Pointer);
            }
            stamp.Add(UiControls.Identity(overview, null));
            options.Add(("ReturnToOverview", "Return to the manager overview", () => overview.SimulateButtonClick()));
        }

        // Only the supervised copy offers an in-place save. Fresh saves can request the exit prompt.
        if (panelName == null && menuRequested && (copy || scope is "saved" or "exported") && portal)
        {
            menu = true;
            allowed = true;
            panelName = copy ? "InvestigationMenu" : "CareerMenu";
            stamp.Add(panels.First(x => x.name == "PortalScreen").Pointer);
            if (copy)
            {
                options.Add(("SaveGame", "Save the investigation copy", () =>
                    GlobalGameModule.ExecuteMenuAction(FMMenuOption.SaveGame, default)));
            }
            options.Add(("QuitGameAndExit", "Request exit from the current test career", () =>
            {
                GlobalGameModule.ExecuteMenuAction(FMMenuOption.QuitGameAndExit, default);
                if (scope == "exported")
                {
                    exitDeadline = Environment.TickCount64 + 60000;
                }
            }));
        }

        if (panelName == null)
        {
            Invalidate();
            return read ? JsonSerializer.Serialize(new { ok = true, present = false }) :
                UiControls.Error("No supported dialog is currently reachable.");
        }

        stamp.Add(panelName);
        stamp.Add(allowed);
        stamp.Add(options.Count);
        var identity = stamp.ToHashCode();
        var now = Environment.TickCount64;
        if (read)
        {
            ticket = new DialogTicket(identity, options.Count, menu, now);
            return JsonSerializer.Serialize(new
            {
                ok = true, present = true, panel = panelName, allowed, texts, dialogId = ticket.Id,
                options = options.Select((o, i) => new { optionId = ticket.Options[i], name = o.Name, label = o.Label })
            });
        }
        if (!allowed || ticket == null)
        {
            return Refuse("This session does not permit a response.");
        }
        var index = ticket.Resolve(request.DialogId, request.Id, identity, now, request.Apply);
        if (index < 0 || index >= options.Count)
        {
            return UiControls.Error("Dialog or option changed, expired or was already answered. Inspect again.");
        }
        var option = options[index];
        var path = $"{panelName}/{index}";
        if (!request.Apply)
        {
            return JsonSerializer.Serialize(new { ok = true, preview = true, kind = option.Name, path, label = option.Label, texts });
        }
        Invalidate();
        controls.Invalidate();
        exitDeadline = 0;
        option.Fire();
        return JsonSerializer.Serialize(new { ok = true, dispatched = true, path, kind = option.Name });
    }

    private static bool IsDialog(string name) => CareerSession.IsSetupDialog(name) ||
        name is "GenericModalDialog" or "TutorialDialog";

    private static string Refuse(string reason)
    {
        Invalidate();
        return UiControls.Error(reason);
    }

    private static IEnumerable<string> Labels(IEnumerable<VisualElement> nodes)
    {
        foreach (var node in nodes)
        {
            if (UiControls.Visible(node) && node.TryCast<TextElement>()?.text is { Length: > 0 } text &&
                !UiControls.InField(node))
            {
                yield return text[..Math.Min(300, text.Length)];
            }
        }
    }

    internal static IEnumerable<VisualElement> Panels(VisualElement root) =>
        Descendants(root).Where(x => x.GetIl2CppType().Name == "Panel" && UiControls.Visible(x));

    internal static IEnumerable<VisualElement> Descendants(VisualElement node)
    {
        var children = node.hierarchy;
        for (var i = 0; i < children.childCount; ++i)
        {
            var child = children.ElementAt(i);
            yield return child;
            foreach (var descendant in Descendants(child))
            {
                yield return descendant;
            }
        }
    }
}
