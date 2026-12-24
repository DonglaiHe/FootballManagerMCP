using System.Text.Json;
using FootballManager.CareerEntry;

namespace FootballManager.Tests;

public class CareerSessionTests
{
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
