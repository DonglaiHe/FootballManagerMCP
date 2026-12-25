using System.Text.Json;
using FootballManager.CareerEntry;

namespace FootballManager.Tests;

public class DialogTests
{
    [Fact]
    public void Only_an_unchanged_dialog_can_consume_one_of_its_own_options()
    {
        var first = new DialogTicket(10, 2, false, 100);
        var other = new DialogTicket(10, 1, false, 100);
        Assert.Equal(-1, first.Resolve(other.Id, first.Options[0], 10, 101, true));
        Assert.Equal(-1, first.Resolve(first.Id, other.Options[0], 10, 101, true));
        Assert.Equal(-1, first.Resolve(first.Id, first.Options[0], 11, 101, true));
        Assert.Equal(-1, first.Resolve(first.Id, first.Options[0], 10, 60100, true));
        Assert.Equal(0, first.Resolve(first.Id, first.Options[0], 10, 101, false));
        Assert.Equal(1, first.Resolve(first.Id, first.Options[1], 10, 102, true));
        Assert.Equal(-1, first.Resolve(first.Id, first.Options[0], 10, 103, true));
    }

    [Fact]
    public void Dialog_protocol_requires_explicit_handles_and_read_only_inspection()
    {
        var id = Guid.NewGuid().ToString("N");
        Assert.Null(new UiRequest("dialog", IncludeMenu: true).Invalid());
        Assert.NotNull(new UiRequest("dialog", Apply: true).Invalid());
        Assert.NotNull(new UiRequest("answer", id).Invalid());
        Assert.NotNull(new UiRequest("answer", "0", DialogId: id).Invalid());
        Assert.Null(new UiRequest("answer", id, DialogId: id).Invalid());
        Assert.NotNull(new UiRequest("click", id, IncludeMenu: true).Invalid());
    }

    [Theory]
    [InlineData("Fixture", true, true, false, null, true)]
    [InlineData("Other", true, true, false, null, false)]
    [InlineData("Fixture", false, true, false, null, false)]
    [InlineData("Fixture", true, false, false, null, false)]
    [InlineData("Fixture", true, true, true, null, false)]
    [InlineData("Fixture", true, true, false, "wrong", false)]
    public void Career_menu_requires_the_bridge_copy_and_protected_preferences(string name, bool test,
        bool kept, bool loading, string? warning, bool allowed)
    {
        var session = JsonSerializer.SerializeToElement(new
        {
            loaded = true, loading, warning, loadedSave = name, isInvestigationSave = test,
            investigationSave = "Fixture", investigationSaveFile = "games/Fixture" + ".fm",
            preferencesKept = kept
        });
        Assert.Equal(allowed, CareerSession.IsTestCopy(session));
        Assert.False(CareerSession.IsTestCopy(default));
    }
}
