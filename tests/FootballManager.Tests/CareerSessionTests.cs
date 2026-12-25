using System.Text.Json;
using FootballManager.CareerEntry;

namespace FootballManager.Tests;

public class CareerSessionTests
{
    [Theory]
    [InlineData("GameCreationBackground", false, true)]
    [InlineData("ManagerCreationScreen", false, false)]
    [InlineData("ManagerCreationScreen", true, true)]
    [InlineData("IntroPanelBackground", true, false)]
    [InlineData("MainMenu", true, false)]
    [InlineData(null, true, false)]
    public void Limits_the_editor_exception_to_requested_manager_creation(string? name, bool requested, bool expected)
    {
        Assert.Equal(expected, CareerSession.IsSetupPanel(name, requested));
    }

    [Theory]
    [InlineData(true, true, null, null, false, null, true)]
    [InlineData(false, true, null, null, false, null, false)]
    [InlineData(true, false, null, null, false, null, false)]
    [InlineData(true, true, "fixture", null, false, null, false)]
    [InlineData(true, true, null, "fixture", false, null, false)]
    [InlineData(true, true, null, null, true, null, false)]
    [InlineData(true, true, null, null, false, "warning", false)]
    public void Only_allows_database_setup_from_this_session(bool openedHere, bool setupPanel,
        string? loadedSave, string? mostRecentSave, bool loading, string? warning, bool expected)
    {
        var session = JsonSerializer.SerializeToElement(new { loaded = true, loading, loadedSave, mostRecentSave, warning });
        Assert.Equal(expected, CareerSession.MayUseSetup(session, openedHere, setupPanel));
        Assert.False(CareerSession.IsIdle(session));
    }

    [Theory]
    [InlineData("""{"loaded":false,"loading":false,"warning":null}""", true)]
    [InlineData("""{"loaded":true,"loading":false,"warning":null}""", false)]
    [InlineData("""{"loaded":false,"loading":true,"warning":null}""", false)]
    [InlineData("""{"loaded":"false","loading":false,"warning":null}""", false)]
    [InlineData("""{"loaded":false,"loading":false,"warning":"unknown"}""", false)]
    [InlineData("""{"loaded":false,"loading":false}""", false)]
    [InlineData("{}", false)]
    [InlineData("null", false)]
    public void Requires_an_explicit_idle_session(string json, bool expected)
    {
        using var session = JsonDocument.Parse(json);
        Assert.Equal(expected, CareerSession.IsIdle(session.RootElement));
    }
}
