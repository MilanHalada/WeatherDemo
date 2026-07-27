using FluentAssertions;
using WeatherDemo.Application.Scheduling;

namespace WeatherDemo.UnitTests.Scheduling;

public class TemperatureRefreshScheduleTests
{
    [Theory]
    [InlineData("2026-07-19T08:00:00Z", "2026-07-18T16:00:00Z")]
    [InlineData("2026-07-19T09:00:00Z", "2026-07-19T09:00:00Z")]
    [InlineData("2026-07-19T12:00:00Z", "2026-07-19T09:00:00Z")]
    [InlineData("2026-07-19T16:00:00Z", "2026-07-19T16:00:00Z")]
    [InlineData("2026-07-19T20:00:00Z", "2026-07-19T16:00:00Z")]
    public void GetCurrentWindowStart_ReturnsExpectedWindow(string now, string expected)
    {
        var result = TemperatureRefreshSchedule.GetCurrentWindowStart(DateTimeOffset.Parse(now));
        result.Should().Be(DateTimeOffset.Parse(expected));
    }

    [Theory]
    [InlineData("2026-07-19T08:00:00Z", "2026-07-19T09:00:00Z")]
    [InlineData("2026-07-19T09:00:00Z", "2026-07-19T16:00:00Z")]
    [InlineData("2026-07-19T16:00:00Z", "2026-07-20T09:00:00Z")]
    public void GetNextRefreshTime_ReturnsExpected(string now, string expected)
    {
        var result = TemperatureRefreshSchedule.GetNextRefreshTime(DateTimeOffset.Parse(now));
        result.Should().Be(DateTimeOffset.Parse(expected));
    }

    [Fact]
    public void NeedsRefresh_WhenNeverRetrieved_ReturnsTrue()
    {
        TemperatureRefreshSchedule.NeedsRefresh(null, DateTimeOffset.Parse("2026-07-19T10:00:00Z"))
            .Should().BeTrue();
    }

    [Fact]
    public void NeedsRefresh_WhenRetrievedInCurrentWindow_ReturnsFalse()
    {
        TemperatureRefreshSchedule.NeedsRefresh(
                DateTimeOffset.Parse("2026-07-19T09:05:00Z"),
                DateTimeOffset.Parse("2026-07-19T12:00:00Z"))
            .Should().BeFalse();
    }

    [Fact]
    public void NeedsRefresh_WhenRetrievedBeforeCurrentWindow_ReturnsTrue()
    {
        TemperatureRefreshSchedule.NeedsRefresh(
                DateTimeOffset.Parse("2026-07-19T08:55:00Z"),
                DateTimeOffset.Parse("2026-07-19T09:01:00Z"))
            .Should().BeTrue();
    }
}
