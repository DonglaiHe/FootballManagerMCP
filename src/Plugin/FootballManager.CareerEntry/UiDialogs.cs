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

    public static void Invalidate() => ticket = null;

    public static string Run(IEnumerable<VisualElement?> roots, UiRequest request, JsonElement session, bool setup,
        UiHandles controls)
    {
        var read = request.Op == "dialog";
        var menuRequested = read ? request.IncludeMenu : ticket?.Menu == true;
        if (read)
        {
            Invalidate();
        }
        var panels = roots.Where(x => x != null).SelectMany(x => Panels(x!)).ToList();
        var copy = CareerSession.IsTestCopy(session);
        var options = new List<(string Name, string Label, Action Fire)>();
        var texts = new List<string>();
        var stamp = new HashCode();
        stamp.Add(session.GetRawText());
        string? panelName = null;
        var menu = false;
        var allowed = false;
        foreach (var panel in panels)
        {
            if (panel.name is not ("GenericModalDialog" or "TutorialDialog" or "ManagerCreationCloseConfirmWindow"
                or "GameCreationCancelConfirmWindow" or "GameCreationAdvancedSetupConfirmWindow"))
            {
                continue;
            }
            var children = Descendants(panel).Where(UiControls.Visible).ToList();
            var buttons = children.Where(x => x.TryCast<SIButton>() != null &&
                x.enabledInHierarchy && UiControls.Reachable(x)).ToList();
            if (buttons.Count == 0)
            {
                continue;
            }
            if (panelName != null)
            {
                return Refuse("Multiple dialogs are reachable.");
            }
            panelName = panel.name;
            allowed = setup || CareerSession.IsIdle(session) ||
                (copy && panelName is "GenericModalDialog" or "TutorialDialog");
            stamp.Add(UiControls.Identity(panel, null));
            texts.AddRange(Labels(children).Take(24));
            foreach (var button in buttons)
            {
                stamp.Add(button.Pointer);
                var label = string.Join(" ", Labels(Descendants(button)));
                options.Add((button.name, label, () => button.Cast<SIButton>().SimulateButtonClick()));
            }
        }

        // These are menu requests on the test copy, never a way to answer a save browser
        // or to press through a second dialog. Refuse unknown overlays on the portal.
        if (panelName == null && menuRequested && copy &&
            panels.Count(x => x.name == "PortalScreen") == 1 &&
            panels.Any(x => x.name == "PortalScreen" && UiControls.Reachable(x)) &&
            panels.All(x => x.name is "GameWorldBackground" or "OverviewTitleBar" or "PortalScreen"
                or "Watermark" or "GameVersion"))
        {
            menu = true;
            allowed = true;
            panelName = "InvestigationMenu";
            stamp.Add(panels.First(x => x.name == "PortalScreen").Pointer);
            options.Add(("SaveGame", "Save the investigation copy", () =>
                Execute(FMMenuOption.SaveGame)));
            options.Add(("QuitGameAndExit", "Request exit from the investigation copy", () =>
                Execute(FMMenuOption.QuitGameAndExit)));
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
        option.Fire();
        return JsonSerializer.Serialize(new { ok = true, dispatched = true, path, kind = option.Name });
    }

    private static void Execute(FMMenuOption option) => GlobalGameModule.ExecuteMenuAction(option, default);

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

    private static IEnumerable<VisualElement> Panels(VisualElement root) =>
        Descendants(root).Where(x => x.GetIl2CppType().Name == "Panel" && UiControls.Visible(x));

    private static IEnumerable<VisualElement> Descendants(VisualElement node)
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
