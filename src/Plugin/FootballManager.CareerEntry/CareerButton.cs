using Il2CppInterop.Runtime;
using SI.Bindable;
using UnityEngine;
using UnityEngine.UIElements;

namespace FootballManager.CareerEntry;

internal static class CareerButton
{
    private static bool sent;
    public static bool OpenedHere => sent;

    // The club, international and draft tiles share a prefix and the same inner button name.
    // Read the live hierarchy on Unity's main thread for both preview and apply.
    public static string Open(bool apply)
    {
        if (sent)
        {
            return "Already requested this session. Check /ui instead of retrying.";
        }

        var documents = UnityEngine.Object.FindObjectsByType(Il2CppType.Of<UIDocument>(), FindObjectsSortMode.InstanceID);
        var matches = new List<SIButton>();
        foreach (var item in documents)
        {
            var document = item.Cast<UIDocument>();
            if (document.isActiveAndEnabled)
            {
                Inspect(document.rootVisualElement, false, false, matches);
            }
        }

        if (matches.Count != 1)
        {
            return $"Refused: expected one active new club career button, found {matches.Count}.";
        }

        var button = matches[0];
        var hit = button.panel.Pick(button.worldBound.center);
        if (hit == null || (hit.Pointer != button.Pointer && !button.Contains(hit)))
        {
            return "Refused: new career button is obscured.";
        }

        if (!apply)
        {
            return "Ready: new club career button visible. Nothing pressed.";
        }

        sent = true;
        button.SimulateButtonClick();
        return "Requested once. Inspect /ui for the next screen. No save requested.";
    }

    private static void Inspect(VisualElement node, bool menu, bool tile, List<SIButton> matches)
    {
        menu |= node.name == "MainMenu";
        tile |= menu && node.name == "MainMenuStartNewCareer";
        if (tile && node.name == "layout-tile-interaction-button" && node.enabledInHierarchy &&
            node.visible && node.worldBound.width > 0 && node.worldBound.height > 0 &&
            node.ClassListContains("anchor-mainmenustartnewcareer") && node.TryCast<SIButton>() is { } button)
        {
            matches.Add(button);
        }

        var children = node.hierarchy;
        for (var i = 0; i < children.childCount; i++)
        {
            Inspect(children.ElementAt(i), menu, tile, matches);
        }
    }
}
