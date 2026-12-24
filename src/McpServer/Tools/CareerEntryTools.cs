using System.ComponentModel;
using System.IO.Pipes;
using System.Text;
using ModelContextProtocol.Server;

namespace McpServer.Tools;

[McpServerToolType]
public static class CareerEntryTools
{
    [McpServerTool(Name = "open_club_career_wizard")]
    [Description("Check whether the start screen offers a new club career. With apply=true, request the wizard once. " +
                 "Requires the optional CareerEntry plugin. Does not choose a club, start simulation or save a game.")]
    public static async Task<string> OpenClubCareerWizard(
        ModelContextProtocol.Server.McpServer server,
        WritePermission permission,
        bool apply = false,
        CancellationToken cancellationToken = default)
    {
        if (apply)
        {
            var refusal = await permission.RefusalAsync(new ElicitedConfirmation(server),
                "Open the new club career wizard on the start screen?", cancellationToken);
            if (refusal is not null)
            {
                return refusal;
            }
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(13));
        var token = deadline.Token;
        try
        {
            using var pipe = new NamedPipeClientStream(".", "mcpfm-club-career-v1", PipeDirection.InOut,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            await pipe.ConnectAsync(1500, token);
            await pipe.WriteAsync(new byte[] { apply ? (byte)1 : (byte)0 }, token);
            await pipe.FlushAsync(token);
            using var reader = new StreamReader(pipe, Encoding.UTF8);
            var result = await reader.ReadToEndAsync(token);
            return string.IsNullOrWhiteSpace(result) ? "No reply. Check the game before retrying." : result;
        }
        catch (TimeoutException)
        {
            return "Cannot connect to the local CareerEntry plugin. Check that the plugin is loaded.";
        }
        catch (Exception error) when (error is IOException or OperationCanceledException)
        {
            return "Outcome unknown. Inspect the game before retrying.";
        }
    }
}
