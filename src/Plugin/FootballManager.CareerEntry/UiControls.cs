using System.Text.Json;
using Il2CppInterop.Runtime;
using SI.Bindable;
using SI.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace FootballManager.CareerEntry;

internal static class UiControls
{
    private static readonly UiHandles Handles = new();
    private static bool requestedEditor;

    public static string Error(string reason) => JsonSerializer.Serialize(new { ok = false, reason });

    public static string Run(UiRequest request, JsonElement session, JsonElement actions, string config)
    {
        var documents = UnityEngine.Object.FindObjectsByType(Il2CppType.Of<UIDocument>(), FindObjectsSortMode.InstanceID);
        var roots = new List<VisualElement?>();
        foreach (var item in documents)
        {
            var doc = item.Cast<UIDocument>();
            roots.Add(doc.isActiveAndEnabled ? doc.rootVisualElement : null);
        }

        var copy = CareerSession.IsTestCopy(session);
        var form = copy ? CareerForm.Capture(roots, session, config) : null;
        if (request.Op == "inspect")
        {
            var rows = new List<object>();
            var count = 0;
            for (var i = 0; i < roots.Count; i++)
            {
                if (roots[i] is { } root)
                {
                    Visit(root, i.ToString(), request, rows, ref count, form);
                }
            }
            return JsonSerializer.Serialize(new { ok = true, count, rows, container = form?.Container, texts = form?.Texts });
        }

        var selecting = roots.Any(x => HasPanel(x, "GameCreationManagerSelectionScreen"));
        requestedEditor = CareerSession.KeepManagerEditor(requestedEditor, selecting, CareerSession.IsIdle(session));
        var setup = CareerButton.OpenedHere && CareerSession.MayUseSetup(session, true,
            roots.Any(x => HasPanel(x, null)));
        if (request.Op is "dialog" or "answer" or "screen" or "saveAs" or "message" or "openMessage" or "tacticSetup" or "selectTactic")
        {
            return UiDialogs.Run(roots, request, session, setup, Handles, actions);
        }
        if (!copy && !CareerSession.IsIdle(session) && !setup)
        {
            return Error("Action blocked outside an idle or verified new career setup.");
        }
        var path = Handles.PathFor(request.Id!, Environment.TickCount64);
        if (path == null || Resolve(roots, path) is not { } target || !Visible(target))
        {
            return Error("Expired or missing target. Inspect again.");
        }

        var kind = Kind(target);
        if (copy && form!.Describe(target).Role == null)
        {
            return Error("No matching local rule for this control and career screen.");
        }
        if (kind == null || !target.enabledInHierarchy || !Reachable(target))
        {
            return Error("Unsupported, disabled or obscured control.");
        }

        var before = State(target, kind);
        var identity = Identity(target, before);
        if (form != null)
        {
            identity = form.Bind(identity);
        }
        if (!Handles.Validate(request.Id!, identity, Environment.TickCount64, false))
        {
            return Error("Control changed. Inspect again.");
        }

        if (UiActions.Prepare(target, kind, request, out var act) is { } reason)
        {
            return Error(reason);
        }

        if (!request.Apply)
        {
            return JsonSerializer.Serialize(new { ok = true, preview = true, path, kind, before,
                role = form?.Describe(target).Role, label = form?.Describe(target).Label });
        }

        if (!Handles.Validate(request.Id!, identity, Environment.TickCount64, true))
        {
            return Error("Expired control.");
        }
        var enteringEditor = request.Op == "click" && kind == "button" &&
            target.name == "AddNewManagerButtonGameStarted" && CareerButton.OpenedHere;
        UiDialogs.Invalidate();
        MessageScreen.Invalidate();
        if (form?.Describe(target).Role == "finish")
        {
            MessageScreen.EndConversation();
        }
        TacticSetup.Invalidate();
        if (setup && kind == "button" && request.Op == "click" &&
            CareerSession.IsManagerStart(selecting, target.name))
        {
            CareerSave.ObserveSetup();
        }
        // Persona pages replace the appearance panel. Going back re-creates it, so keep
        // the grant until the manager picker returns, not just for the lifetime of one panel.
        requestedEditor |= enteringEditor && selecting && setup;
        act!();
        // A control may be replaced by a whole new panel during a click.
        var attached = target.panel != null;
        var after = attached ? State(target, kind) : null;
        return JsonSerializer.Serialize(new { ok = true, dispatched = true, path, kind, before, attached, after });
    }

    private static bool HasPanel(VisualElement? node, string? exact)
    {
        if (node == null)
        {
            return false;
        }
        if ((exact != null ? node.name == exact : CareerSession.IsSetupPanel(node.name, requestedEditor))
            && node.GetIl2CppType().Name == "Panel" && Visible(node))
        {
            return true;
        }
        var children = node.hierarchy;
        for (var i = 0; i < children.childCount; ++i)
        {
            if (HasPanel(children.ElementAt(i), exact))
            {
                return true;
            }
        }
        return false;
    }

    private static VisualElement? Resolve(List<VisualElement?> roots, string path)
    {
        var segments = path.Split('/').Select(int.Parse).ToArray();
        var element = roots.ElementAtOrDefault(segments[0]);
        foreach (var index in segments.Skip(1))
        {
            if (element == null || index >= element.hierarchy.childCount)
            {
                return null;
            }
            element = element.hierarchy.ElementAt(index);
        }
        return element;
    }

    internal static bool Visible(VisualElement element)
    {
        return element.visible && element.worldBound.width > 0 && element.worldBound.height > 0 && element.panel != null;
    }

    internal static bool Reachable(VisualElement node)
    {
        var hit = node.panel.Pick(node.worldBound.center);
        return hit != null && (hit.Pointer == node.Pointer || node.Contains(hit));
    }

    internal static string? Kind(VisualElement node)
    {
        if (node.TryCast<VirtualisedList>() != null) { return "virtual"; }
        if (node.TryCast<StreamedListView>() != null) { return "stream"; }
        if (node.TryCast<BindableTextEditBox>() is { } edit) { return edit.IsPassword || edit.KeyboardSecure ? null : "edit"; }
        if (node.TryCast<BindableIntEditBox>() != null) { return "number"; }
        if (node.TryCast<SIButton>() != null) { return "button"; }
        if (node.TryCast<SICheckBox>() != null) { return "check"; }
        if (node.TryCast<SIRadioButton>() != null) { return "radio"; }
        if (node.TryCast<SIDropdown>() != null) { return "dropdown"; }
        if (node.TryCast<TextField>() is { } field) { return field.isPasswordField || Protected(node) ? null : "text"; }
        if (node.TryCast<IntegerField>() is { } number) { return number.isPasswordField ? null : "integer"; }
        if (node.TryCast<DropdownField>() != null) { return "choices"; }
        if (node.TryCast<BaseVerticalCollectionView>() != null) { return "list"; }
        if (node.TryCast<Toggle>() != null && !node.ClassListContains("radio-toggle")) { return "toggle"; }
        if (node.TryCast<ScrollView>() != null) { return "scroll"; }
        if (node.TryCast<Button>() != null) { return "submit"; }
        return null;
    }

    internal static object? State(VisualElement node, string? kind)
    {
        switch (kind)
        {
            case "stream":
                return new { count = node.Cast<StreamedListView>().ItemCount };
            case "virtual":
                var virtualList = node.Cast<VirtualisedList>();
                return new { count = virtualList.Cast<SI.UI.Focus.IFocusListSource>().ItemCount,
                    offset = virtualList.ScrollOffset, limit = virtualList.MaxScrollOffset() };
            case "dropdown":
                var dropdown = node.Cast<SIDropdown>();
                return new { index = dropdown.SelectedIndex, count = dropdown.ChoicesCount, open = dropdown.IsOpen };
            case "choices":
                var choices = node.Cast<DropdownField>();
                return new { choices.index, count = choices.choices?.Count ?? 0 };
            case "list":
                var list = node.Cast<BaseVerticalCollectionView>();
                return new { index = list.selectedIndex, count = list.itemsSource?.Cast<Il2CppSystem.Collections.ICollection>().Count ?? 0 };
            case "text":
                var field = node.Cast<TextField>();
                return new { length = field.value?.Length ?? 0, field.isReadOnly, field.maxLength };
            case "edit":
                var entry = node.Cast<BindableTextEditBox>();
                return new { entry.MaxLength, entry.HasInput };
            case "integer":
                return new { node.Cast<IntegerField>().isReadOnly };
            case "check":
                return new { value = node.Cast<SICheckBox>().Value };
            case "toggle":
                return new { node.Cast<Toggle>().value };
            case "radio":
                return new { node.Cast<SIRadioButton>().value };
            case "scroll":
                var view = node.Cast<ScrollView>();
                return new { view.scrollOffset.x, view.scrollOffset.y, maxX = view.horizontalScroller.highValue,
                    maxY = view.verticalScroller.highValue };
            default:
                return null;
        }
    }

    internal static string[] Classes(VisualElement node)
    {
        var list = node.classList;
        var result = new string[list.Count];
        for (var i = 0; i < list.Count; i++)
        {
            result[i] = list[i];
        }
        return result;
    }

    private static bool Protected(VisualElement node)
    {
        for (var p = node; p != null; p = p.parent)
        {
            if (p.TryCast<BindableTextEditBox>() is { } edit && (edit.IsPassword || edit.KeyboardSecure))
            {
                return true;
            }
        }
        return false;
    }

    internal static bool InField(VisualElement node)
    {
        for (var p = node; p != null; p = p.parent)
        {
            if (p.TryCast<TextField>() != null || p.TryCast<IntegerField>() != null ||
                p.TryCast<BindableTextEditBox>() != null || p.TryCast<BindableIntEditBox>() != null)
            {
                return true;
            }
        }
        return false;
    }

    internal static int Identity(VisualElement node, object? state)
    {
        // Recycled rows can retain the very same VisualElement. Treat text as an opaque
        // change signal only. No decision depends on a translated word.
        var hash = new HashCode();
        hash.Add(state);
        if (node.TryCast<StreamedListView>() != null || node.TryCast<VirtualisedList>() != null)
        {
            var owner = UiActions.Popup(node)?.ParentDropdown;
            hash.Add(owner?.Pointer);
            hash.Add(owner?.SelectedIndex);
            hash.Add(owner?.IsOpen);
        }
        for (var p = node; p != null; p = p.parent)
        {
            hash.Add(p.Pointer);
            hash.Add(p.name);
        }
        foreach (var token in Classes(node))
        {
            hash.Add(token);
        }
        hash.Add(node.TryCast<TextField>()?.value);
        hash.Add(node.TryCast<IntegerField>()?.value);
        HashChildren(node, ref hash);
        return hash.ToHashCode();
    }

    private static void HashChildren(VisualElement node, ref HashCode hash)
    {
        hash.Add(node.TryCast<TextElement>()?.text);
        var children = node.hierarchy;
        for (var i = 0; i < children.childCount; i++)
        {
            HashChildren(children.ElementAt(i), ref hash);
        }
    }

    private static void Visit(VisualElement node, string path, UiRequest query, List<object> rows, ref int count, CareerForm? form)
    {
        if (query.Under is { } scope && path != scope && !path.StartsWith(scope + "/") &&
            !scope.StartsWith(path + "/"))
        {
            return;
        }

        if (Visible(node))
        {
            var type = node.GetIl2CppType().Name;
            var name = node.name;
            var kind = Kind(node);
            if (query.Matches(path, name, type, query.ClassName == null || node.ClassListContains(query.ClassName), kind != null)
                && count++ >= query.Skip && rows.Count < query.Take)
            {
                var enabled = node.enabledInHierarchy;
                var reachable = kind != null && Reachable(node);
                var state = State(node, kind);
                var info = form?.Describe(node);
                string? id = null;
                if (kind != null && reachable && enabled && (form == null || info?.Role != null))
                {
                    var identity = Identity(node, state);
                    id = Handles.Add(path, form?.Bind(identity) ?? identity, Environment.TickCount64);
                }
                var label = node.TryCast<TextElement>()?.text;
                var text = string.IsNullOrWhiteSpace(label) || InField(node) ? null : label[..Math.Min(label.Length, 140)];
                rows.Add(new { path, type, name, classes = Classes(node), kind, enabled, reachable, state, text, id,
                    role = info?.Role, advised = info?.Advised, label = info?.Label });
            }
        }

        var children = node.hierarchy;
        for (var i = 0; i < children.childCount; i++)
        {
            Visit(children.ElementAt(i), $"{path}/{i}", query, rows, ref count, form);
        }
    }
}
