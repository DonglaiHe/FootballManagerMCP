using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using FootballManager.Plugin;

namespace FootballManager.CareerEntry;

[BepInPlugin("mcpfm.careerentry", "Club career entry", "0.6.1")]
[BepInDependency("mcpfm.bridge")]
public sealed class CareerEntryPlugin : BasePlugin
{
    private readonly CancellationTokenSource stop = new();
    private static readonly HttpClient Bridge = new(new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false })
    {
        BaseAddress = new Uri("http://localhost:5121/"),
        Timeout = TimeSpan.FromSeconds(6)
    };

    public override void Load()
    {
        _ = Task.Run(ServeAsync);
    }

    public override bool Unload()
    {
        stop.Cancel();
        return true;
    }

    private async Task ServeAsync()
    {
        while (!stop.IsCancellationRequested)
        {
            try
            {
                using var pipe = new NamedPipeServerStream("mcpfm-club-career-v1", PipeDirection.InOut, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(stop.Token);
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
                deadline.CancelAfter(TimeSpan.FromSeconds(10));
                var token = deadline.Token;
                var command = new byte[1];
                if (await pipe.ReadAsync(command.AsMemory(), token) != 1 || command[0] > UiFrame.Prefix)
                {
                    continue;
                }

                var result = command[0] == UiFrame.Prefix
                    ? await HandleUiAsync(await UiFrame.ReadBodyAsync(pipe, token), token)
                    : await HandleAsync(command[0] == 1, token);
                await pipe.WriteAsync(Encoding.UTF8.GetBytes(result), token);
                await pipe.FlushAsync(token);
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
                break;
            }
            catch (Exception error)
            {
                Log.LogWarning($"Career entry request ended: {error.GetType().Name}");
                await Task.Delay(400);
            }
        }
    }

    private static async Task<string> HandleUiAsync(UiRequest request, CancellationToken token)
    {
        if (request.Invalid() is { } error)
        {
            return UiControls.Error(error);
        }
        using var response = JsonDocument.Parse(await Bridge.GetStringAsync("session", token));
        var session = response.RootElement.Clone();
        JsonElement actions = default;
        if (request.Op is "message" or "openMessage" && CareerSession.IsTestCopy(session))
        {
            using var record = JsonDocument.Parse(await Bridge.GetStringAsync(MessageNavigation.Query(request.MessageId!.Value), token));
            actions = record.RootElement.Clone();
            using var current = JsonDocument.Parse(await Bridge.GetStringAsync("session", token));
            if (current.RootElement.GetRawText() != session.GetRawText())
            {
                return UiControls.Error("Session changed while reading message.");
            }
        }
        var config = "";
        if (CareerSession.IsTestCopy(session) && request.Op is "inspect" or "click" or "select" or "scroll")
        {
            var file = new FileInfo(Path.Combine(Paths.ConfigPath, "mcpfm.careerentry.controls.json"));
            if (file.Exists && file.Length <= 65536)
            {
                config = await File.ReadAllTextAsync(file.FullName, token);
            }
        }
        MainThreadDispatcher.RequestExpiry.Value = token;
        try
        {
            var result = await MainThreadDispatcher.RunAsync(() => UiControls.Run(request, session, actions, config)).WaitAsync(token);
            return result;
        }
        catch (Exception exception)
        {
            return UiControls.Error($"UI outcome uncertain ({exception.GetType().Name}). Inspect before retrying.");
        }
    }

    private static async Task<string> HandleAsync(bool apply, CancellationToken token)
    {
        // No career action can run on a loaded save or during a load.
        using var session = JsonDocument.Parse(await Bridge.GetStringAsync("session", token));
        if (!CareerSession.IsIdle(session.RootElement))
        {
            return "Refused: the bridge did not confirm an idle start screen.";
        }

        MainThreadDispatcher.RequestExpiry.Value = token;
        return await MainThreadDispatcher.RunAsync(() => CareerButton.Open(apply)).WaitAsync(token);
    }
}
