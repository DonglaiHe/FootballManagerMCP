using System.Text.Json;
using FootballManager.CareerEntry;

namespace FootballManager.Tests;

public class CareerSaveTests
{
    [Fact]
    public void A_verified_export_can_be_observed_without_unlocking_other_saves()
    {
        const string diagnostic = "The game opened Example B, not the investigation copy /load asked for. " +
            "It's the user's own save: write nothing, and leave quitting or playing it to whoever watches.";
        static JsonElement State(string? warning = diagnostic, string file = "Example B", bool kept = true,
            bool loading = false, string recent = "Example B", string? path = "Example A.fm") =>
            JsonSerializer.SerializeToElement(new
            {
                loaded = true, loading, warning, loadedSave = file, mostRecentSave = recent, preferencesKept = kept,
                isInvestigationSave = false, investigationSave = "Example A", investigationSaveFile = path
            });
        static bool Matches(JsonElement session) => CareerSession.MatchesExport(session, "Example A", "Example B");
        Assert.True(Matches(State()));
        Assert.False(CareerSession.IsNamedWorld(State(), "Example B"));
        Assert.False(CareerSession.IsTestCopy(State()));
        Assert.False(CareerSession.CanSaveAs("exported", true));
        Assert.False(Matches(State("Unexpected warning")));
        Assert.False(Matches(State(null)));
        Assert.False(Matches(State(file: "Other")));
        Assert.False(Matches(State(recent: "Other")));
        Assert.False(Matches(State(kept: false)));
        Assert.False(Matches(State(loading: true)));
        Assert.False(Matches(State(path: null)));
        Assert.False(CareerSession.MatchesExport(State(), "Other", "Example B"));
        Assert.False(CareerSession.MatchesExport(State(), "Example A", "Other"));
    }

    [Fact]
    public void Browser_requires_a_clear_portal_and_a_verified_local_destination()
    {
        string[] keys = ["GameWorldBackground", "PortalScreen", "SaveGameBrowser"];
        Assert.True(CareerSession.SaveBrowserOnly(keys));
        Assert.False(CareerSession.SaveBrowserOnly([.. keys, "GenericModalDialog"]));
        Assert.False(CareerSession.SaveBrowserOnly([.. keys, "SaveGameBrowser"]));
        Assert.False(CareerSession.SaveBrowserOnly(["SaveGameBrowser"]));
        Assert.Equal("SelectLocal", CareerSession.SaveStep(1, true, "Fixture", "Fixture"));
        Assert.Equal("Wait", CareerSession.SaveStep(0, true, "Fixture", "Fixture"));
        Assert.Equal("Wait", CareerSession.SaveStep(1, false, "Fixture", "Fixture"));
        Assert.Equal("Wait", CareerSession.SaveStep(-1, false, "Fixture", "Fixture"));
        Assert.Equal("SetSaveName", CareerSession.SaveStep(0, false, "Other", "Fixture"));
        Assert.Equal("SaveGameAs", CareerSession.SaveStep(0, false, "Fixture", "Fixture"));
        Assert.NotNull(new UiRequest("saveAs", Value: "Example", SaveStep: "Delete").Invalid());
        Assert.NotNull(new UiRequest("screen", SaveStep: "SelectLocal").Invalid());
        Assert.False(UiRequest.ValidSaveName(new string('x', 64)));
    }

    [Fact]
    public void The_footer_back_button_and_the_reset_button_share_a_name()
    {
        const string button = "buttons-button-base-default";
        Assert.True(CareerSession.IsAppearanceBack(button, "reset-changes-button", "save-reset-buttons"));
        Assert.False(CareerSession.IsAppearanceBack(button, null, "save-reset-buttons"));
        Assert.False(CareerSession.IsAppearanceBack(button, "reset-changes-button", "Other"));
    }

    [Fact]
    public void Welcome_needs_the_new_world_and_no_competing_prompt()
    {
        string[] keys = ["GameWorldBackground", "PortalScreen", "GameCreationLoadingScreen", "OverviewTitleBar"];
        Assert.True(CareerSession.IsWelcome("new", keys));
        Assert.Equal("dialog", CareerSession.Blocker("new", keys, false));
        Assert.False(CareerSession.IsWelcome("saved", keys));
        Assert.False(CareerSession.IsWelcome("protected", keys));
        Assert.False(CareerSession.IsWelcome("new", [.. keys, "GameCreationLoadingScreen"]));
        Assert.False(CareerSession.IsWelcome("new", [.. keys, "GenericModalDialog"]));
        Assert.False(CareerSession.IsWelcome("new", [.. keys, "Unexpected"]));
        Assert.False(CareerSession.IsWelcome("new", ["PortalScreen", "GameWorldBackground"]));
    }

    [Fact]
    public void Appearance_back_is_independent_of_the_editor_flag_but_never_runs_on_a_loaded_file()
    {
        static JsonElement Session(string? file = null, bool loading = false) =>
            JsonSerializer.SerializeToElement(new
            {
                loaded = true, loading, warning = (string?)null, loadedSave = file, mostRecentSave = file
            });
        string[] panels = ["IntroPanelBackground", "ManagerCreationScreen", "GameVersion"];
        Assert.True(CareerSession.CanReturnFromAppearance(Session(), true, panels));
        Assert.True(CareerSession.CanReturnFromAppearance(Session(), true, [.. panels, "ManagerCreationCloseConfirmWindow"]));
        Assert.False(CareerSession.CanReturnFromAppearance(Session(), false, panels));
        Assert.False(CareerSession.CanReturnFromAppearance(Session("Fixture"), true, panels));
        Assert.False(CareerSession.CanReturnFromAppearance(Session(loading: true), true, panels));
        Assert.False(CareerSession.CanReturnFromAppearance(Session(), true, [.. panels, "Other"]));
        Assert.False(CareerSession.CanReturnFromAppearance(Session(), true, [.. panels, "ManagerCreationScreen"]));
    }

    [Fact]
    public void A_round_trip_through_persona_pages_keeps_the_appearance_grant_until_the_picker()
    {
        var editor = CareerSession.KeepManagerEditor(true, selecting: false, idle: false);
        Assert.True(CareerSession.IsSetupPanel("ManagerCreationScreen", editor));
        Assert.False(CareerSession.KeepManagerEditor(editor, selecting: true, idle: false));
        Assert.False(CareerSession.KeepManagerEditor(editor, selecting: false, idle: true));
        Assert.False(CareerSession.KeepManagerEditor(false, selecting: false, idle: false));
        Assert.False(CareerSession.IsManagerStart(false, "button-primary-trailing-icon-label"));
        Assert.False(CareerSession.IsManagerStart(true, "AddNewManagerButtonGameStarted"));
        Assert.True(CareerSession.IsManagerStart(true, "button-primary-trailing-icon-label"));
    }

    [Fact]
    public void Stable_save_requires_two_matching_samples_after_the_last_write()
    {
        var save = new SaveObservation();
        Assert.False(save.Ready(0, 1, 1, true));
        Assert.False(save.Ready(1, 2, 2000, true));
        Assert.False(save.Ready(3, 2, 4000, true));
        Assert.False(save.Ready(3, 3, 6000, true));
        Assert.False(save.Ready(3, 3, 8000, false));
        Assert.False(save.Ready(3, 3, 10000, true));
        Assert.False(save.Ready(3, 3, 11499, true));
        Assert.True(save.Ready(3, 3, 11500, true));
        Assert.False(save.Ready(3, 3, 1, true));
    }

    [Fact]
    public void Panel_keys_distinguish_loading_from_an_idle_session()
    {
        Assert.Equal("progress", CareerSession.Blocker("idle", ["ApplicationProgressPanel"], false));
        Assert.Equal("progress", CareerSession.Blocker("idle", ["MainMenu", "LoadingScreen"], false));
        Assert.Equal("dialog", CareerSession.Blocker("idle", ["GameCreationLoadDataBaseDialogScreen"], false));
        Assert.Equal("dialog", CareerSession.Blocker("idle", ["AddNationsModal"], false));
        Assert.Equal("outsidePortal", CareerSession.Blocker("new", ["Other"], false));
        Assert.Equal("protected", CareerSession.Blocker("protected", [], true));
        Assert.Null(CareerSession.Blocker("new", ["PortalScreen", "GameWorldBackground"], true));
    }

    [Theory]
    [InlineData("Trial 01", true)]
    [InlineData("示例_1", true)]
    [InlineData("Trial.fm", false)]
    [InlineData("../Fixture", false)]
    [InlineData("A\\B", false)]
    [InlineData("File:stream", false)]
    [InlineData(" a", false)]
    [InlineData("x ", false)]
    [InlineData("Nul", false)]
    [InlineData("LPT1", false)]
    [InlineData("COM9", false)]
    [InlineData("", false)]
    public void Only_new_local_stems_are_accepted(string name, bool valid)
    {
        Assert.Equal(valid, new UiRequest("saveAs", Value: name).Invalid() == null);
        Assert.Equal(valid, new UiRequest("saveAs", Apply: true, Value: name).Invalid() == null);
    }

    [Fact]
    public void Screen_reads_cannot_be_used_as_writes()
    {
        Assert.Null(new UiRequest("screen").Invalid());
        Assert.NotNull(new UiRequest("screen", Apply: true).Invalid());
        Assert.NotNull(new UiRequest("screen", Value: "Example").Invalid());
        Assert.NotNull(new UiRequest("saveAs", IncludeMenu: true, Value: "Example").Invalid());
        Assert.NotNull(new UiRequest("saveAs", Value: new string('x', 65)).Invalid());
    }

    [Theory]
    [InlineData("new", true)]
    [InlineData("saved", true)]
    [InlineData("investigation", true)]
    [InlineData("protected", false)]
    [InlineData("idle", false)]
    [InlineData("setup", false)]
    [InlineData("saving", false)]
    public void Saving_needs_the_right_world_and_a_clear_portal(string scope, bool allowed)
    {
        string[] keys = ["PortalScreen", "GameWorldBackground", "Watermark"];
        Assert.Equal(allowed, CareerSession.CanSaveAs(scope, CareerSession.PortalOnly(keys)));
        Assert.False(CareerSession.CanSaveAs(scope, false));
        Assert.False(CareerSession.PortalOnly([.. keys, "Other"]));
        Assert.False(CareerSession.PortalOnly([.. keys, "PortalScreen"]));
        Assert.False(CareerSession.PortalOnly(["PortalScreen"]));
    }

    [Theory]
    [InlineData("Fixture", false, null, true)]
    [InlineData("Other", false, null, false)]
    [InlineData("Fixture", true, null, false)]
    [InlineData("Fixture", false, "unexpected", false)]
    public void Recheck_the_saved_name(string recent, bool loading, string? warning, bool expected)
    {
        var state = JsonSerializer.SerializeToElement(new
        {
            loaded = true, loading, warning, loadedSave = "Fixture", mostRecentSave = recent
        });
        Assert.Equal(expected, CareerSession.IsNamedWorld(state, "Fixture"));
        Assert.False(CareerSession.IsNamedWorld(state, "Other"));
        Assert.False(CareerSession.IsNamedWorld(state, null));
    }
}
