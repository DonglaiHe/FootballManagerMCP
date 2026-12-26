using System.ComponentModel;
using ModelContextProtocol.Server;

namespace McpServer.Tools;

[McpServerToolType]
public static class ClubVisionTools
{
    [McpServerTool(Name = "get_club_vision", ReadOnly = true)]
    [Description("Read the manager's visible current and long-term club objectives and selected competition expectations. A missing selection is unresolved. These are not all negotiated terms. Does not accept or change objectives.")]
    public static async Task<string> GetClubVision(IHttpClientFactory httpFactory, CancellationToken cancellationToken = default)
    {
        var http = httpFactory.CreateClient("FootballManagerApi");
        var response = await http.GetAsync("/api/v1/club-vision", cancellationToken);
        return await response.ReadContentOrError();
    }
}
