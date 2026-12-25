using System.Globalization;
using Il2CppInterop.Runtime;
using SI.Bindable;
using SI.UI;
using UnityEngine.UIElements;

namespace FootballManager.CareerEntry;

internal static class UiActions
{
    // A popup's list only highlights a row. Its owning dropdown sends the value
    // to the form, including the searchable combobox's commit callback.
    internal static StreamedDropdownList? Popup(VisualElement node)
    {
        for (var current = node; current != null; current = current.parent)
        {
            if (current.TryCast<StreamedDropdownList>() is { } popup)
            {
                return popup;
            }
        }
        return null;
    }

    public static string? Prepare(VisualElement node, string kind, UiRequest request, out Action? act)
    {
        act = null;
        if (request.Op == "select" && kind is "virtual" or "stream" && Popup(node) is { } popup)
        {
            var owner = popup.ParentDropdown;
            var index = request.Index!.Value;
            if (owner == null || !owner.IsOpen || owner.ChoicesPending || owner.ChoicesCount != popup.ItemCount ||
                index >= popup.ItemCount || !popup.IsItemSelectable(index) || owner.DoesChoiceAtIndexHaveASublist(index))
            {
                return "Open a ready popup and select a selectable leaf row.";
            }
            act = () => owner.TriggerSelectionEvent(index);
            return null;
        }
        switch (request.Op, kind)
        {
            case ("click", "button"):
                act = () => node.Cast<SIButton>().SimulateButtonClick();
                break;
            case ("click", "submit"):
                act = () =>
                {
                    var submit = NavigationSubmitEvent.GetPooled();
                    try
                    {
                        submit.target = node.Cast<IEventHandler>();
                        node.SendEvent(submit);
                    }
                    finally
                    {
                        submit.Dispose();
                    }
                };
                break;
            case ("click", "dropdown"):
                act = () => node.Cast<SIDropdown>().ShowDropdown();
                break;
            case ("click", "radio"):
                act = () => node.Cast<SIRadioButton>().OnClickedOrSubmitted();
                break;
            case ("click", "check"):
                act = () => node.Cast<SICheckBox>().SimulateCheckboxClick();
                break;
            case ("click", "toggle"):
                var toggle = node.Cast<Toggle>();
                act = () => toggle.value = !toggle.value;
                break;
            case ("input", "edit"):
                var edit = node.Cast<BindableTextEditBox>();
                if (edit.IsPassword || edit.KeyboardSecure ||
                    (edit.MaxLength > 0 && request.Value!.Length > edit.MaxLength))
                {
                    return "Field is protected or text exceeds limit.";
                }
                act = () =>
                {
                    edit.StartEdit();
                    edit.ApplyKeyboardText(request.Value!);
                    edit.EndEdit();
                };
                break;
            case ("input", "number"):
                var numeric = node.Cast<BindableIntEditBox>();
                if (!int.TryParse(request.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
                {
                    return "Expected a 32-bit integer.";
                }
                act = () =>
                {
                    numeric.StartEdit();
                    numeric.ApplyKeyboardText(request.Value!);
                    numeric.EndEdit();
                };
                break;
            case ("input", "text"):
                var field = node.Cast<TextField>();
                if (field.isReadOnly || field.isPasswordField ||
                    (field.maxLength >= 0 && request.Value!.Length > field.maxLength))
                {
                    return "Field is protected or text exceeds limit.";
                }
                act = () =>
                {
                    field.Focus();
                    field.value = request.Value!;
                    field.Blur();
                };
                break;
            case ("input", "integer"):
                var number = node.Cast<IntegerField>();
                if (number.isReadOnly || number.isPasswordField ||
                    !int.TryParse(request.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
                {
                    return "Expected an editable integer field and a 32-bit integer.";
                }
                act = () => number.value = value;
                break;
            case ("select", "dropdown"):
                var dropdown = node.Cast<SIDropdown>();
                if (request.Index >= dropdown.ChoicesCount || dropdown.ChoicesPending)
                {
                    return "Dropdown choices not ready or index out of range.";
                }
                // Updating SelectedIndex alone leaves the model and parent dropdown unchanged.
                // Use the same selection event as the menu row.
                act = () => dropdown.TriggerSelectionEvent(request.Index!.Value);
                break;
            case ("select", "choices"):
                var choices = node.Cast<DropdownField>();
                if (request.Index >= (choices.choices?.Count ?? 0))
                {
                    return "Index out of range.";
                }
                act = () => choices.index = request.Index!.Value;
                break;
            case ("select", "stream"):
                var stream = node.Cast<StreamedListView>();
                if (request.Index >= stream.ItemCount || !stream.IsItemSelectable(request.Index!.Value))
                {
                    return "The requested row cannot be selected.";
                }
                act = () => stream.SetListSelection(request.Index!.Value);
                break;
            case ("select", "virtual"):
                var rows = node.Cast<VirtualisedList>();
                if (request.Index >= rows.Cast<SI.UI.Focus.IFocusListSource>().ItemCount ||
                    !rows.IsItemSelectable(request.Index!.Value))
                {
                    return "The requested row cannot be selected.";
                }
                act = () => rows.SetSelection(request.Index!.Value);
                break;
            case ("scroll", "virtual"):
                var scroller = node.Cast<VirtualisedList>();
                if (request.Horizontal || scroller.MaxScrollOffset() <= 0)
                {
                    return "Expected a scrollable vertical list.";
                }
                var offset = Math.Clamp(scroller.ScrollOffset + request.Delta!.Value, 0, scroller.MaxScrollOffset());
                if (offset == scroller.ScrollOffset)
                {
                    return "Scroll limit reached.";
                }
                act = () => scroller.SetScrollOffset(offset, true);
                break;
            case ("select", "list"):
                var list = node.Cast<BaseVerticalCollectionView>();
                if (request.Index >= (list.itemsSource?.Cast<Il2CppSystem.Collections.ICollection>().Count ?? 0))
                {
                    return "Index out of range.";
                }
                act = () => list.SetSelection(request.Index!.Value);
                break;
            case ("scroll", "scroll"):
                var view = node.Cast<ScrollView>();
                var bar = request.Horizontal ? view.horizontalScroller : view.verticalScroller;
                if (bar.highValue <= bar.lowValue)
                {
                    return "Scroll view content already fits.";
                }
                var next = Math.Clamp(bar.value + request.Delta!.Value, bar.lowValue, bar.highValue);
                if (next == bar.value)
                {
                    return "Scroll limit reached.";
                }
                act = () => bar.value = next;
                break;
            default:
                return "Operation does not match control kind.";
        }
        return null;
    }
}
