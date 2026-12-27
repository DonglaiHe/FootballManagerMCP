using System.Text.Json;
using FM.UI;
using Il2CppInterop.Runtime;
using SI.Bindable;
using UnityEngine.UIElements;

namespace FootballManager.CareerEntry;

// One unobstructed form per inspection. Match within the exact container,
// never against translated captions or underlying portal controls.
internal sealed class CareerForm
{
    private readonly Dictionary<IntPtr, (string Role, bool Advised, string Label)> controls = new();
    private int stamp;
    public string? Container { get; private set; }
    public string[] Texts { get; private set; } = [];

    public static CareerForm Capture(List<VisualElement?> roots, JsonElement session, string config)
    {
        var form = new CareerForm();
        if (!CareerSession.IsTestCopy(session) || config.Length == 0)
        {
            return form;
        }
        var panels = roots.Where(x => x != null).SelectMany(x => UiDialogs.Panels(x!)).ToArray();
        var keys = panels.Select(x => x.name).ToArray();
        var world = panels.FirstOrDefault(x => x.name == "GameWorldBackground");
        var invitation = world == null ? null : MessageScreen.ConversationStep(world.Pointer, keys);
        var rules = CareerControlRule.Parse(config).Where(r => r.OnScreen(keys, invitation)).ToArray();
        if (rules.Select(r => r.Panel).Distinct().Count() != 1)
        {
            return form;
        }
        var panel = panels.Single(x => x.name == rules[0].Panel);
        var containers = UiDialogs.Descendants(panel).Prepend(panel).Where(x => UiControls.Visible(x) &&
            rules.Any(r => r.Container == x.name)).ToArray();
        if (containers.Length != 1)
        {
            return form;
        }
        var root = containers[0];
        form.Container = root.name;
        form.Texts = Labels(root).Take(128).ToArray();
        var hash = new HashCode();
        hash.Add(config);
        hash.Add(session.GetRawText());
        foreach (var p in panels)
        {
            hash.Add(p.Pointer);
            hash.Add(p.name);
        }
        hash.Add(root.Pointer);
        foreach (var text in form.Texts)
        {
            hash.Add(text);
        }
        foreach (var node in UiDialogs.Descendants(root).Where(UiControls.Visible))
        {
            if (UiControls.Kind(node) is not { } kind)
            {
                continue;
            }
            var parents = new List<string>();
            for (var p = node.parent; p != null && p.Pointer != root.Pointer; p = p.parent)
            {
                parents.Add(p.name);
            }
            parents.Add(root.name);
            var button = node.TryCast<SIButton>();
            var evt = button?.Events?.Count == 1 ? button.Events[0]?.GetIl2CppType().Name : null;
            var classes = UiControls.Classes(node);
            var matches = rules.Where(r => r.Container == root.name &&
                r.Matches(kind, node.name, classes, parents.ToArray(), evt)).ToArray();
            if (matches.Length != 1)
            {
                continue;
            }
            var rule = matches[0];
            var advised = rule.Advice != null && UiDialogs.Descendants(node)
                .Any(x => x.name == rule.Advice && UiControls.Visible(x));
            var label = string.Join(" ", Labels(node).Take(5));
            hash.Add(UiControls.Identity(node, UiControls.State(node, kind)));
            hash.Add(node.enabledInHierarchy);
            hash.Add(advised);
            hash.Add(label);
            form.controls.Add(node.Pointer, (rule.Role, advised, label));
        }
        form.stamp = hash.ToHashCode();
        return form;
    }

    private static IEnumerable<string> Labels(VisualElement root) =>
        UiDialogs.Descendants(root).Where(UiControls.Visible)
            .Where(x => !UiControls.InField(x)).Select(x => x.TryCast<TextElement>()?.text)
            .OfType<string>().Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x[..Math.Min(256, x.Length)]);

    public (string? Role, bool Advised, string? Label) Describe(VisualElement target) =>
        controls.TryGetValue(target.Pointer, out var info) ? info : (null, false, null);

    public int Bind(int identity) => HashCode.Combine(stamp, identity);
}
