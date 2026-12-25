using FootballManager.CareerEntry;
using McpServer.Tools;
using System.Text.Json;

namespace FootballManager.Tests;

public class UiInteractionTests
{
    private const string Id = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

    [Theory]
    [InlineData("0/1", "Row", "Button", true, true)]
    [InlineData("0/1/8", "Row", "Button", true, true)]
    [InlineData("0/10", "Row", "Button", true, false)]
    [InlineData("0/1", "RowAlt", "Button", true, false)]
    [InlineData("0/1", "Row", "OtherButton", true, false)]
    [InlineData("0/1", "Row", "Button", false, false)]
    public void Filters_match_complete_keys(string path, string name, string type, bool hasClass, bool expected)
    {
        var query = new UiRequest("inspect", Name: "Row", Type: "Button", Under: "0/1", ClassName: "action");
        Assert.Equal(expected, query.Matches(path, name, type, hasClass, true));
    }

    [Theory]
    [InlineData("input", "", null, null, true)]
    [InlineData("input", "É中", null, null, true)]
    [InlineData("input", "\n", null, null, false)]
    [InlineData("input", null, null, null, false)]
    [InlineData("select", null, -1, null, false)]
    [InlineData("select", null, 0, null, true)]
    [InlineData("scroll", null, null, 0f, false)]
    [InlineData("scroll", null, null, -99f, true)]
    [InlineData("scroll", null, null, float.NaN, false)]
    [InlineData("scroll", null, null, float.PositiveInfinity, false)]
    [InlineData("scroll", null, null, 10001f, false)]
    [InlineData("click", null, null, null, true)]
    [InlineData("other", null, null, null, false)]
    public void Validates_arguments(string op, string? text, int? index, float? delta, bool valid)
    {
        var request = new UiRequest(op, Id, Value: text, Index: index, Delta: delta);
        Assert.False(request.Apply);
        Assert.Equal(valid, request.Invalid() == null);
    }

    [Fact]
    public void Refuses_bad_selectors_and_unbounded_pages()
    {
        Assert.NotNull(new UiRequest("click", "0/1").Invalid());
        Assert.NotNull(new UiRequest("input", Id, Value: new string('x', 513)).Invalid());
        Assert.NotNull(new UiRequest("inspect", Apply: true).Invalid());
        Assert.NotNull(new UiRequest("inspect", Skip: -1).Invalid());
        Assert.NotNull(new UiRequest("inspect", Take: 201).Invalid());
        Assert.NotNull(new UiRequest("inspect", Name: "").Invalid());
    }

    [Fact]
    public void Recycled_or_expired_controls_cannot_dispatch()
    {
        var handles = new UiHandles();
        var key = handles.Add("0/1", 42, 10);
        var other = handles.Add("0/2", 43, 10);
        Assert.False(handles.Validate(key, 65, 20, true));
        Assert.False(handles.Validate(key, 42, 180010, true));
        Assert.True(handles.Validate(key, 42, 20, false));
        Assert.True(handles.Validate(key, 42, 21, true));
        Assert.False(handles.Validate(key, 42, 22, true));
        Assert.Null(handles.PathFor(other, 22));
    }

    [Fact]
    public async Task Frame_round_trips_non_ascii_and_rejects_truncation()
    {
        var request = new UiRequest("input", Id, true, "測試 à");
        using var pipe = new MemoryStream();
        await UiFrame.WriteAsync(pipe, request, default);
        pipe.Position = 0;
        Assert.Equal(UiFrame.Prefix, pipe.ReadByte());
        Assert.Equal(request, await UiFrame.ReadBodyAsync(pipe, default));
        pipe.Position = 1;
        pipe.SetLength(pipe.Length - 1);
        await Assert.ThrowsAsync<EndOfStreamException>(() => UiFrame.ReadBodyAsync(pipe, default));
        using var invalid = new MemoryStream(new byte[] { 255, 255 });
        await Assert.ThrowsAsync<InvalidDataException>(() => UiFrame.ReadBodyAsync(invalid, default));
    }

    [Fact]
    public async Task Wait_requires_a_selector_and_bounded_deadline()
    {
        foreach (var response in new[] { await UiTools.Wait(), await UiTools.Wait("Row", timeoutMs: 30001) })
        {
            using var parsed = JsonDocument.Parse(response);
            Assert.False(parsed.RootElement.GetProperty("ok").GetBoolean());
        }
    }
}
