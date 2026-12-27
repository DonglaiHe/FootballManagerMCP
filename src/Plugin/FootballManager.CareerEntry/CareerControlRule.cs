using System.Text.Json;

namespace FootballManager.CareerEntry;

// Trusted local configuration only. A request cannot supply or change rules.
internal sealed record CareerControlRule(string Panel, string Container, string Within, string Kind,
    string? Name, string? Class, string? Event, string Role, string? Advice = null)
{
    public static CareerControlRule[] Parse(string json)
    {
        CareerControlRule[]? rules;
        try
        {
            rules = JsonSerializer.Deserialize<CareerControlRule[]>(json);
        }
        catch (JsonException)
        {
            return [];
        }
        if (rules is not { Length: > 0 and <= 128 } || rules.Any(r => r == null || !r.Valid()))
        {
            return [];
        }
        return rules;
    }

    private static bool Key(string? value) => value is { Length: > 0 and <= 128 } &&
        value.All(c => char.IsLetterOrDigit(c) || c is '_' or '-');

    private bool Valid() => Key(Panel) && Panel.EndsWith("Tool", StringComparison.Ordinal) &&
        Key(Container) && Key(Within) && (Key(Name) || Key(Class)) &&
        (Advice == null || Key(Advice)) && (Kind switch
        {
            "button" => Key(Name) && Key(Event) && Role is "next" or "finish" or "back",
            "radio" or "check" or "toggle" => Role == "choice",
            "dropdown" or "choices" or "list" or "stream" or "virtual" => Role == "select",
            "scroll" => Role == "scroll",
            _ => false
        });

    public bool OnScreen(string[] panels) =>
        panels.Count(x => x == Panel) == 1 && panels.Count(x => x == "OverviewTitleBar") == 1 &&
        panels.Count(x => x == "GameWorldBackground") == 1 && panels.Count(x => x == "PortalScreen") <= 1 &&
        panels.All(x => x == Panel || x is "GameWorldBackground" or "OverviewTitleBar" or "PortalScreen"
            or "Watermark" or "GameVersion");

    public bool Matches(string kind, string name, string[] classes, string[] parents, string? eventType) =>
        kind == Kind && (Name == null || Name == name) && (Class == null || classes.Contains(Class)) &&
        parents.Contains(Within) && (Event == null || Event == eventType);
}
