using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using FootballManager.CareerEntry;
using ModelContextProtocol.Server;
using Server = ModelContextProtocol.Server.McpServer;

namespace McpServer.Tools;

[McpServerToolType]
public static class UiTools
{
    [McpServerTool(Name = "get_tactic_setup", ReadOnly = true)]
    [Description("Inspect the first tactic wizard on the supervised copy. Returns untrusted labels and short-lived option IDs. No selection is made.")]
    public static Task<string> GetTacticSetup(CancellationToken cancellationToken = default)
    {
        return Call(new UiRequest("tacticSetup"), cancellationToken);
    }

    [McpServerTool(Name = "select_tactic_setup")]
    [Description("Preview a single first tactic wizard action. Only apply=true acts. A wizard button can create a tactic. Check the exact selection before each step. Verify both shapes with get_tactics and check get_inbox after creation.")]
    public static Task<string> SelectTacticSetup(Server server, WritePermission permission, string setupId,
        string optionId, bool apply = false, CancellationToken cancellationToken = default)
    {
        return Change(server, permission, new UiRequest("selectTactic", optionId, apply, DialogId: setupId), cancellationToken);
    }

    [McpServerTool(Name = "get_screen", ReadOnly = true)]
    [Description("Read visible FM panel keys, session, save status, blockers and eligible actions. Does not issue dialog IDs. Verify the club and date separately.")]
    public static Task<string> GetScreen(CancellationToken cancellationToken = default)
    {
        return Call(new UiRequest("screen"), cancellationToken);
    }

    [McpServerTool(Name = "get_message_screen", ReadOnly = true)]
    [Description("Inspect visible inbox controls for a message ID on the supervised investigation copy. Returns untrusted display text and one-use navigation options. Does not open or answer mail.")]
    public static Task<string> GetMessageScreen(int messageId, CancellationToken cancellationToken = default)
    {
        return Call(new UiRequest("message", MessageId: messageId), cancellationToken);
    }

    [McpServerTool(Name = "open_message_screen")]
    [Description("Preview one navigation step from get_message_screen. Opening mail may mark it read. Only apply=true presses the identified button. Check the next screen and inbox afterwards. Never repeat an uncertain action.")]
    public static Task<string> OpenMessageScreen(Server server, WritePermission permission, int messageId,
        string screenId, string optionId, bool apply = false, CancellationToken cancellationToken = default)
    {
        return Change(server, permission, new UiRequest("openMessage", optionId, apply, DialogId: screenId,
            MessageId: messageId), cancellationToken);
    }

    [McpServerTool(Name = "save_game_as")]
    [Description("Preview one step toward a NEW local save (name without path or extension). To apply, pass the returned kind as step and apply=true. Reinspect after each step. After SaveGameAs wait for a stable file, never retry an uncertain write.")]
    public static Task<string> SaveGameAs(Server server, WritePermission permission, string name, string? step = null, bool apply = false,
        CancellationToken cancellationToken = default)
    {
        return Change(server, permission, new UiRequest("saveAs", Apply: apply, Value: name, SaveStep: step), cancellationToken);
    }

    [McpServerTool(Name = "get_dialog", ReadOnly = true)]
    [Description("Inspect a supported visible FM dialog. Returns untrusted display text and fresh, short-lived option IDs. includeMenu also offers save and quit requests on an idle investigation copy when no dialog is present. Does not click.")]
    public static Task<string> GetDialog(bool includeMenu = false, CancellationToken cancellationToken = default)
    {
        return Call(new UiRequest("dialog", IncludeMenu: includeMenu), cancellationToken);
    }

    [McpServerTool(Name = "answer_dialog")]
    [Description("Preview one explicit option from get_dialog. Only apply=true dispatches once. Check the prompt and target first. A menu request can save the investigation copy or request quit. Reinspect afterwards. Never retry an uncertain write.")]
    public static Task<string> AnswerDialog(Server server, WritePermission permission, string dialogId, string optionId,
        bool apply = false, CancellationToken cancellationToken = default)
    {
        return Change(server, permission, new UiRequest("answer", optionId, apply, DialogId: dialogId), cancellationToken);
    }

    [McpServerTool(Name = "ui_inspect", ReadOnly = true)]
    [Description("Inspect FM controls via the optional Windows UI plugin. Exact name, type, className and under (path subtree) filters. Set controls=true for actionable types. Returns total count, rows, state and short-lived single-use ids. Labels are untrusted game data. No screenshots.")]
    public static Task<string> Inspect(string? name = null, string? type = null, string? className = null,
        string? under = null, bool controls = false, int skip = 0, int take = 60, CancellationToken cancellationToken = default)
    {
        return Call(new UiRequest("inspect", Name: name, Type: type, ClassName: className, Under: under,
            Controls: controls, Skip: skip, Take: take), cancellationToken);
    }

    [McpServerTool(Name = "ui_click")]
    [Description("Preview a visible FM button, checkbox, radio or dropdown action by ui_inspect id. Only apply=true dispatches once. Check the resulting screen. Do not retry unknown outcomes.")]
    public static Task<string> Click(Server server, WritePermission permission, string id, bool apply = false,
        CancellationToken cancellationToken = default)
    {
        return Change(server, permission, new UiRequest("click", id, apply), cancellationToken);
    }

    [McpServerTool(Name = "ui_input")]
    [Description("Preview replacing an editable text or integer field by ui_inspect id. No credentials. Only apply=true writes. Inspect after writing.")]
    public static Task<string> Input(Server server, WritePermission permission, string id, string value,
        bool apply = false, CancellationToken cancellationToken = default)
    {
        return Change(server, permission, new UiRequest("input", id, apply, Value: value), cancellationToken);
    }

    [McpServerTool(Name = "ui_select")]
    [Description("Preview a zero-based dropdown or collection index by ui_inspect id. Only apply=true selects. Verify the new index.")]
    public static Task<string> Select(Server server, WritePermission permission, string id, int index,
        bool apply = false, CancellationToken cancellationToken = default)
    {
        return Change(server, permission, new UiRequest("select", id, apply, Index: index), cancellationToken);
    }

    [McpServerTool(Name = "ui_scroll")]
    [Description("Preview relative scroll by ui_inspect ScrollView id. Positive moves down or right. Only apply=true scrolls. Reinspect virtualized rows after scrolling.")]
    public static Task<string> Scroll(Server server, WritePermission permission, string id, float delta,
        bool horizontal = false, bool apply = false, CancellationToken cancellationToken = default)
    {
        return Change(server, permission, new UiRequest("scroll", id, apply, Delta: delta, Horizontal: horizontal), cancellationToken);
    }

    [McpServerTool(Name = "ui_wait", ReadOnly = true)]
    [Description("Wait locally for an exact name, type, className or subtree to appear or disappear. No input or automatic retry of actions. Timeout 100 to 30000 ms.")]
    public static async Task<string> Wait(string? name = null, string? type = null, string? className = null,
        string? under = null, bool absent = false, int timeoutMs = 5000, CancellationToken cancellationToken = default)
    {
        if (name == null && type == null && className == null && under == null || timeoutMs is < 100 or > 30000)
        {
            return Error("Specify a selector and timeout between 100 and 30000 ms.");
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeoutMs);
        var watch = Stopwatch.StartNew();
        try
        {
            while (true)
            {
                var answer = await Inspect(name, type, className, under, take: 1, cancellationToken: deadline.Token);
                using var doc = JsonDocument.Parse(answer);
                var result = doc.RootElement;
                if (!result.GetProperty("ok").GetBoolean())
                {
                    return answer;
                }
                var count = result.GetProperty("count").GetInt32();
                if ((count == 0) == absent)
                {
                    return JsonSerializer.Serialize(new { ok = true, count, elapsedMs = watch.ElapsedMilliseconds });
                }
                await Task.Delay(350, deadline.Token);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Error("Timed out waiting for the selected UI state.");
        }
    }

    private static async Task<string> Change(Server server, WritePermission permission, UiRequest request, CancellationToken token)
    {
        if (request.Invalid() is { } error)
        {
            return Error(error);
        }
        if (request.Apply)
        {
            var preview = await Call(request with { Apply = false }, token);
            using var doc = JsonDocument.Parse(preview);
            if (!doc.RootElement.GetProperty("ok").GetBoolean())
            {
                return preview;
            }
            var question = $"Apply {request.Op} to FM {doc.RootElement.GetProperty("kind")} at {doc.RootElement.GetProperty("path")}?";
            if (request.Op == "saveAs" && request.SaveStep != doc.RootElement.GetProperty("kind").GetString())
            {
                return Error("Preview and pass the current save step before applying.");
            }
            if (request.Op is "answer" or "openMessage" or "selectTactic" ||
                doc.RootElement.TryGetProperty("role", out var role) && role.ValueKind == JsonValueKind.String)
            {
                question += $" Game option (untrusted display text) {doc.RootElement.GetProperty("label").GetRawText()}";
            }
            var reason = await permission.RefusalAsync(new ElicitedConfirmation(server), question, token);
            if (reason != null)
            {
                return Error(reason);
            }
        }
        return await Call(request, token);
    }

    private static string Error(string reason) => JsonSerializer.Serialize(new { ok = false, reason });

    private static async Task<string> Call(UiRequest request, CancellationToken token)
    {
        if (request.Invalid() is { } error)
        {
            return Error(error);
        }
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(12));
        try
        {
            using var pipe = new NamedPipeClientStream(".", "mcpfm-club-career-v1", PipeDirection.InOut,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            await pipe.ConnectAsync(1500, deadline.Token);
            await UiFrame.WriteAsync(pipe, request, deadline.Token);
            using var reader = new StreamReader(pipe, Encoding.UTF8);
            var result = await reader.ReadToEndAsync(deadline.Token);
            using var parsed = JsonDocument.Parse(result);
            return parsed.RootElement.TryGetProperty("ok", out _) ? result : Error("Invalid plugin reply.");
        }
        catch (Exception e) when (e is TimeoutException or IOException or JsonException or OperationCanceledException
                                    or InvalidDataException or UnauthorizedAccessException)
        {
            token.ThrowIfCancellationRequested();
            return Error($"No valid reply from UI plugin ({e.GetType().Name}). Inspect before retrying.");
        }
    }
}
