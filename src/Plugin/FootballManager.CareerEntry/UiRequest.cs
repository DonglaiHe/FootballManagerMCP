namespace FootballManager.CareerEntry;

// Kept in the plugin and linked into the MCP build so both ends validate the same protocol.
public sealed record UiRequest(
    string Op, string? Id = null, bool Apply = false, string? Value = null, int? Index = null,
    float? Delta = null, bool Horizontal = false, string? Name = null, string? Type = null,
    string? ClassName = null, string? Under = null, bool Controls = false, int Skip = 0, int Take = 60,
    string? DialogId = null, bool IncludeMenu = false, string? SaveStep = null, int? MessageId = null)
{
    public const int MaxBytes = 8192;

    // Accept a stem only. A dot, a drive, a device or a directory must never reach FM.
    public static bool ValidSaveName(string? value)
    {
        if (value is not { Length: >= 1 and <= 63 } || value.Trim() != value ||
            !value.All(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_'))
        {
            return false;
        }
        var stem = value.ToUpperInvariant();
        return stem is not ("CON" or "PRN" or "AUX" or "NUL") &&
               !(stem.Length == 4 && (stem[..3] is "COM" or "LPT") && char.IsDigit(stem[3]));
    }

    public string? Invalid()
    {
        if (Op == "tacticSetup")
        {
            return this == new UiRequest(Op) ? null : "Tactic setup inspection takes no arguments.";
        }
        if (Op == "selectTactic")
        {
            return Guid.TryParseExact(Id, "N", out _) && Guid.TryParseExact(DialogId, "N", out _) &&
                   this == new UiRequest(Op, Id, Apply, DialogId: DialogId)
                ? null : "Use the setup and option IDs from get_tactic_setup.";
        }
        if (Op is "message" or "openMessage" || MessageId != null)
        {
            if (MessageId is not > 0 || Value != null || Name != null || Type != null || Under != null ||
                ClassName != null || Index != null || Delta != null || Controls || Horizontal || Skip != 0 ||
                Take != 60 || IncludeMenu || SaveStep != null)
            {
                return "Expected a positive message id and no other control parameters.";
            }
            return (Op == "message" && !Apply && Id == null && DialogId == null) ||
                   (Op == "openMessage" && Guid.TryParseExact(DialogId, "N", out _) && Guid.TryParseExact(Id, "N", out _))
                ? null : "Inspect a message first and use its screen and option IDs.";
        }
        if (SaveStep != null && (Op != "saveAs" || SaveStep is not ("OpenSaveBrowser" or "SelectLocal" or "SetSaveName" or "SaveGameAs")))
        {
            return "Invalid save step.";
        }
        if (Op == "dialog")
        {
            return !Apply && Id == null && DialogId == null ? null : "Dialog inspection is read-only.";
        }
        if (Op == "answer")
        {
            return Guid.TryParseExact(DialogId, "N", out _) && Guid.TryParseExact(Id, "N", out _)
                ? null : "Use the dialog and option IDs from get_dialog.";
        }
        if (DialogId != null || IncludeMenu)
        {
            return "Dialog parameters require a dialog operation.";
        }
        if (Op is "screen" or "saveAs")
        {
            if (Id != null || Name != null || Type != null || Under != null || ClassName != null ||
                Index != null || Delta != null || Controls || Horizontal || Skip != 0 || Take != 60)
            {
                return "Unexpected control parameters.";
            }
            if (Op == "screen")
            {
                return !Apply && Value == null ? null : "Screen inspection is read-only.";
            }
            return ValidSaveName(Value) ? null : "Use a local save name without extension or path.";
        }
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
