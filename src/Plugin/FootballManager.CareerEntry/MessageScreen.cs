using System.Text.Json;
using FM.UI;
using Il2CppInterop.Runtime;
using SI.Bindable;
using SI.Bindable.Reference.Core;
using SI.Core;
using UnityEngine.UIElements;

namespace FootballManager.CareerEntry;

internal static class MessageScreen
{
    private static DialogTicket? ticket;
    private static int opened;
    private static string? step;
    private static IntPtr background;
    internal static string? ConversationStep(IntPtr world, string[] panels)
    {
        if (CareerControlRule.ConversationPanel(step) is not { } panel)
        {
            return null;
        }
        if (world != background || opened <= 0 || !panels.Contains(panel))
        {
            step = null;
            return null;
        }
        return step;
    }

    internal static void EndConversation()
    {
        if (CareerControlRule.ConversationPanel(step) != null)
        {
            step = null;
        }
    }
    public static void Invalidate() => ticket = null;

    // A NewsItemReference's cached field can be zero. Use the same identifier
    // pairs that the bridge reads for the inbox, including on recycled rows.
    private static int UniqueId(NewsItemReference? item)
    {
        var names = PropertyIdentifierSet.Instance;
        var pairs = item?.m_id;
        for (var i = 0; i < (pairs?.Count ?? 0); ++i)
        {
            var pair = pairs![i];
            if (names.HasID(pair.m_id) && names.GetInfo(pair.m_id).Name == "UniqueId")
            {
                return pair.m_value;
            }
        }
        return 0;
    }

    private static int NewsId(SIButton button)
    {
        if (button.Events?.Count != 1 ||
            button.Events[0]?.TryCast<SetNewsActionDataOnPanelEventContext>() is not { } context)
        {
            return 0;
        }
        var bound = UniqueId(context.m_newsItemReference);
        MessagesStreamedObjectList? list = null;
        for (var parent = button.parent; parent != null && list == null; parent = parent.parent)
        {
            list = parent.TryCast<MessagesStreamedObjectList>();
        }
        var row = list?.ListElement?.FindActiveItemContaining(button);
        if (row == null || row.Index < 0 || row.Index >= list!.ItemCount)
        {
            return bound;
        }
        var entry = list.GetItemFromView(row.Index);
        var item = entry?.TryCast<NewsItemReference>() ??
            entry?.TryCast<ReferenceTypedValue>()?.m_value?.TryCast<NewsItemReference>();
        var fromList = UniqueId(item);
        return bound == 0 ? fromList : fromList == 0 || bound == fromList ? bound : 0;
    }

    private static bool InActionBar(SIButton button)
    {
        var list = false;
        for (var p = button.parent; p != null; p = p.parent)
        {
            if (p.name == "Actions" && p.TryCast<WrappedObjectList>() != null)
            {
                list = true;
            }
            if (p.name == "PortalMessageBindingRoot")
            {
                return list;
            }
        }
        return false;
    }

    private static string[] AncestorNames(VisualElement node, VisualElement panel)
    {
        var names = new List<string>();
        for (var p = node.parent; p != null && p.Pointer != panel.Pointer; p = p.parent)
        {
            names.Add(p.name);
        }
        return names.ToArray();
    }

    public static string Run(UiRequest request, JsonElement session, List<VisualElement> panels, bool copy,
        bool portal, UiHandles controls, JsonElement message)
    {
        var keys = panels.Select(x => x.name).ToArray();
        var id = request.MessageId!.Value;
        if (!copy || !CareerSession.IsTestCopy(session) || keys.Count(k => k == "GameWorldBackground") != 1)
        {
            opened = 0;
            Invalidate();
            return UiControls.Error("Requires a supervised investigation copy.");
        }
        var world = panels.Single(x => x.name == "GameWorldBackground").Pointer;
        if (world != background)
        {
            background = world;
            opened = 0;
            Invalidate();
        }
        var options = new List<(string Kind, string Label, SIButton Button)>();
        var active = new List<int>();
        var inMessages = MessageNavigation.MessagePanel(keys);
        var tactics = MessageNavigation.TacticsCard(keys, opened, id, step);
        var returned = MessageNavigation.ReturnedCard(keys, opened, id, step);
        var landing = MessageNavigation.SetPiecesLanding(keys, opened, id, step);
        var wizardVisible = false;
        var editors = 0;
        var replies = new List<(string Label, SIButton Button)>();
        var details = new List<object>();
        var labels = new List<string>();
        var hash = new HashCode();
        hash.Add(session.GetRawText());
        hash.Add(id);
        hash.Add(opened);
        hash.Add(step);
        hash.Add(message.GetRawText());
        foreach (var panel in panels)
        {
            hash.Add(panel.Pointer);
            hash.Add(panel.name);
            if (panel.name is "OverviewTitleBar" or "GameWorldBackground" or "Watermark" or "GameVersion")
            {
                continue;
            }
            foreach (var node in UiDialogs.Descendants(panel).Where(UiControls.Visible))
            {
                if (panel.name == "OnThePitchSetPiecesTool")
                {
                    wizardVisible |= node.name == "SetPieceWizard";
                    if (node.name == "SelectBar")
                    {
                        editors++;
                        hash.Add(node.Pointer);
                    }
                }
                if (panel.name != "PortalScreen" && labels.Count < 160 &&
                    node.TryCast<TextElement>()?.text is {Length: > 0} text && !UiControls.InField(node))
                {
                    labels.Add(text[..Math.Min(512, text.Length)]);
                }
                if (node.TryCast<SIButton>() is not { } button || !node.enabledInHierarchy || !UiControls.Reachable(node))
                {
                    continue;
                }
                var row = panel.name is "PortalScreen" or "PortalMessagesTool" && node.name == "NewsItemButton" && node.ClassListContains("message-button");
                if (panel.name == "PortalScreen" && (!row || !portal))
                {
                    continue;
                }
                var label = string.Join(" ", UiDialogs.Descendants(node).Where(UiControls.Visible)
                    .Where(x => !UiControls.InField(x)).Select(x => x.TryCast<TextElement>()?.text)
                    .Where(x => !string.IsNullOrWhiteSpace(x)).Take(6));
                var bound = row ? NewsId(button) : 0;
                var events = new List<string>();
                for (var i = 0; i < (button.Events?.Count ?? 0); ++i)
                {
                    var entry = button.Events![i];
                    if (entry != null)
                    {
                        events.Add(entry.GetIl2CppType().Name);
                    }
                }
                details.Add(new { panel = panel.name, node.name, label, bound, events });
                // The landing page opens the questionnaire. Later pages can use the same
                // button and event to commit preferences, so require the exact start state.
                if (landing && panel.name == "OnThePitchSetPiecesTool" &&
                    MessageNavigation.WizardStart(node.name, events, AncestorNames(node, panel)))
                {
                    options.Add(("BeginSetPiecesWizard", label, button));
                }
                if ((tactics || returned) && panel.name == "TacticsIntroductionDynamicCard" && events.Count == 1 &&
                    MessageNavigation.CardButton(node.name, events[0], node.ClassListContains("anchor-tactics")) is { } kind)
                {
                    if (tactics)
                    {
                        options.Add((kind, label, button));
                    }
                    else if (kind == "BackToMessage")
                    {
                        options.Add(("BackToPortal", label, button));
                    }
                }
                if (row && inMessages && node.parent?.ClassListContains("message-last-selected") == true)
                {
                    active.Add(bound);
                }
                if (inMessages && panel.name == "PortalMessagesTool" && events.Count == 1 &&
                    events[0] == "SpeakToActionEventContext" && InActionBar(button))
                {
                    replies.Add((label, button));
                }
                if (row && (portal || inMessages) && bound == id)
                {
                    options.Add(("OpenMessage", label, button));
                }
            }
        }
        if (inMessages && active.Contains(id))
        {
            options.Clear();
            if (active.Count == 1 && opened == id)
            {
                var actions = MessageNavigation.Read(message, id, replies.Select(x => x.Label).ToArray());
                for (var i = 0; i < actions.Length; i++)
                {
                    if (actions[i] is { } action)
                    {
                        options.Add((action, replies[i].Label, replies[i].Button));
                    }
                }
            }
        }
        if (options.Count > 1 && (!tactics || options.Select(x => x.Kind).Distinct().Count() != options.Count))
        {
            options.Clear();
        }
        if (MessageNavigation.CanLeaveMessages(keys, active, id) && UiDialogs.BackButton(panels) is { } back)
        {
            options.Add(("BackToPortal", "", back));
        }
        if (options.Count == 0 && MessageNavigation.CanLeaveSetPieces(keys, opened, id, step,
            message, wizardVisible, editors) && UiDialogs.BackButton(panels) is { } leave)
        {
            options.Add(("LeaveSetPieces", "", leave));
        }
        foreach (var option in options)
        {
            hash.Add(UiControls.Identity(option.Button, option.Kind));
        }
        var now = Environment.TickCount64;
        var stamp = hash.ToHashCode();
        if (request.Op == "message")
        {
            ticket = new DialogTicket(stamp, options.Count, false, now);
            return JsonSerializer.Serialize(new { ok = true, messageId = id, panels = keys, opened, active, labels, details,
                screenId = ticket.Id, options = options.Select((o, i) => new { optionId = ticket.Options[i], kind = o.Kind, label = o.Label }) });
        }
        var index = ticket?.Resolve(request.DialogId, request.Id, stamp, now, request.Apply) ?? -1;
        if (index < 0 || index >= options.Count)
        {
            return UiControls.Error("Message screen changed, expired or was already used.");
        }
        var chosen = options[index];
        var path = $"message/{id}/{chosen.Kind}";
        if (!request.Apply)
        {
            return JsonSerializer.Serialize(new { ok = true, preview = true, kind = chosen.Kind, path, label = chosen.Label });
        }
        Invalidate();
        UiDialogs.Invalidate();
        controls.Invalidate();
        opened = id;
        step = chosen.Kind;
        chosen.Button.SimulateButtonClick();
        return JsonSerializer.Serialize(new { ok = true, dispatched = true, kind = chosen.Kind, path });
    }
}
