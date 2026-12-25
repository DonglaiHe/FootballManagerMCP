namespace FootballManager.CareerEntry;

// Kept in the plugin and linked into the MCP build so both ends validate the same protocol.
public sealed record UiRequest(
    string Op, string? Id = null, bool Apply = false, string? Value = null, int? Index = null,
    float? Delta = null, bool Horizontal = false, string? Name = null, string? Type = null,
    string? ClassName = null, string? Under = null, bool Controls = false, int Skip = 0, int Take = 60)
{
    public const int MaxBytes = 8192;

    public string? Invalid()
    {
        if (Op == "inspect")
        {
            if (Apply || Id != null || Skip < 0 || Take is < 1 or > 200 ||
                new[] { Name, Type, ClassName, Under }.Any(x => x is { Length: 0 or > 512 }))
            {
                return "Invalid inspection filters or page.";
            }
            return null;
        }

        if (!Guid.TryParseExact(Id, "N", out _))
        {
            return "Use a current control id from ui_inspect.";
        }

        return Op switch
        {
            "click" => null,
            "input" when Value != null && Value.Length <= 512 && !Value.Any(char.IsControl) => null,
            "select" when Index is >= 0 and <= 100000 => null,
            "scroll" when Delta is { } d && float.IsFinite(d) && Math.Abs(d) is > 0 and <= 10000 => null,
            _ => "Unsupported operation or invalid value, index or scroll distance."
        };
    }

    public bool Matches(string path, string? name, string type, bool hasClass, bool control)
    {
        return (Name == null || Name == name) && (Type == null || Type == type) &&
               (ClassName == null || hasClass) && (!Controls || control) &&
               (Under == null || path == Under || path.StartsWith(Under + "/", StringComparison.Ordinal));
    }
}
