using System.Text.Json;
using Il2CppInterop.Runtime;
using SI.Bindable;
using UnityEngine.UIElements;

namespace FootballManager.CareerEntry;

// FM has no active tactic yet. Limit setup to the creation tile, never the
// ordinary planner's lineup, role, training or match controls.
internal static class TacticSetup
{
    private static DialogTicket? ticket;
    public static void Invalidate() => ticket = null;

    private static IEnumerable<VisualElement> Parents(VisualElement node)
    {
        for (var parent = node.parent; parent != null; parent = parent.parent)
        {
            yield return parent;
        }
    }

    private static IEnumerable<string> Labels(VisualElement container) =>
        UiDialogs.Descendants(container).Where(UiControls.Visible)
            .Where(x => !UiControls.InField(x)).Select(x => x.TryCast<TextElement>()?.text)
            .OfType<string>().Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x[..Math.Min(256, x.Length)]);

    public static string Run(UiRequest request, JsonElement session, List<VisualElement> panels, bool copy, UiHandles handles)
    {
        if (!copy || !CareerSession.IsTestCopy(session) || !CareerSession.PlannerOnly(panels.Select(x => x.name).ToArray()))
        {
            Invalidate();
            return UiControls.Error("Requires an unobstructed tactical planner on the supervised copy.");
        }
        var planner = panels.Single(x => x.name == "TacticalPlannerTool");
        var tiles = UiDialogs.Descendants(planner).Where(x =>
            x.name == "TacticalPlannerCreateNewTactic" && UiControls.Visible(x)).ToArray();
        var options = new List<(string Kind, string Label, string Name, bool Selected, Action Fire)>();
        var hash = new HashCode();
        hash.Add(session.GetRawText());
        foreach (var panel in panels)
        {
            hash.Add(panel.Pointer);
            hash.Add(panel.name);
        }
        string[] texts = [];
        if (tiles.Length == 1)
        {
            var tile = tiles[0];
            texts = Labels(tile).Take(160).ToArray();
            hash.Add(tile.Pointer);
            foreach (var text in texts)
            {
                hash.Add(text);
            }
            foreach (var node in UiDialogs.Descendants(tile).Where(UiControls.Visible))
            {
                var radio = node.TryCast<SIRadioButton>();
                var button = node.TryCast<SIButton>();
                if (radio == null && button == null)
                {
                    continue;
                }
                var selected = radio?.value == true;
                hash.Add(UiControls.Identity(node, selected));
                hash.Add(node.enabledInHierarchy);
                if (!node.enabledInHierarchy)
                {
                    continue;
                }
                var label = string.Join(" ", Labels(node).Take(5));
                var parents = Parents(node).TakeWhile(p => p.Pointer != tile.Pointer).ToArray();
                if (!UiControls.Reachable(node))
                {
                    var scroll = parents.Select(x => x.TryCast<ScrollView>()).FirstOrDefault(x => x != null);
                    if (radio != null && scroll != null && UiControls.Reachable(scroll))
                    {
                        options.Add(("Reveal", label, node.name, selected, () => scroll.ScrollTo(node)));
                    }
                    continue;
                }
                if (radio != null)
                {
                    options.Add(("Choose", label, node.name, selected, radio.OnClickedOrSubmitted));
                }
                else if (button != null && parents.Any(x => x.name is "actions" or "containment-options"))
                {
                    var kind = parents.Any(x => x.name == "actions") ? "WizardButton" : "Choose";
                    options.Add((kind, label, node.name, false, () => button.SimulateButtonClick()));
                }
            }
        }
        else if (tiles.Length == 0)
        {
            var bar = panels.Single(x => x.name == "OverviewTitleBar");
            var back = UiDialogs.Descendants(bar).Where(x => x.name == "BackButton" &&
                x.ClassListContains("ios-back-button") && x.enabledInHierarchy && UiControls.Visible(x) &&
                UiControls.Reachable(x) && x.TryCast<SIButton>() != null).ToArray();
            if (back.Length == 1)
            {
                hash.Add(back[0].Pointer);
                options.Add(("Back", "", back[0].name, false, () => back[0].Cast<SIButton>().SimulateButtonClick()));
            }
        }
        foreach (var option in options)
        {
            hash.Add(option.Kind);
            hash.Add(option.Label);
            hash.Add(option.Selected);
        }
        var stamp = hash.ToHashCode();
        var now = Environment.TickCount64;
        if (request.Op == "tacticSetup")
        {
            ticket = new DialogTicket(stamp, options.Count, false, now);
            return JsonSerializer.Serialize(new { ok = true, creating = tiles.Length == 1, texts, setupId = ticket.Id,
                options = options.Select((o, i) => new { optionId = ticket.Options[i], kind = o.Kind, name = o.Name,
                    label = o.Label, selected = o.Selected }) });
        }
        var index = ticket?.Resolve(request.DialogId, request.Id, stamp, now, request.Apply) ?? -1;
        if (index < 0 || index >= options.Count || options[index].Selected)
        {
            return UiControls.Error("Unavailable, selected or stale tactic option. Inspect again.");
        }
        var choice = options[index];
        var path = $"TacticalPlannerTool/{choice.Kind}/{index}";
        if (!request.Apply)
        {
            return JsonSerializer.Serialize(new { ok = true, preview = true, path, kind = choice.Kind, label = choice.Label });
        }
        Invalidate();
        UiDialogs.Invalidate();
        MessageScreen.Invalidate();
        handles.Invalidate();
        choice.Fire();
        return JsonSerializer.Serialize(new { ok = true, dispatched = true, path, kind = choice.Kind });
    }
}
