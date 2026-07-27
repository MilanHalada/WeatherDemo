using FluentAssertions;
using WeatherDemo.Domain.Cities;
using WeatherDemo.Domain.Temperatures;

namespace WeatherDemo.UnitTests.Domain;

public class SupportedCityTests
{
    [Theory]
    [InlineData("bratislava", 1)]
    [InlineData("PRAHA", 2)]
    [InlineData("Budapest", 3)]
    [InlineData("vieden", 4)]
    public void TryParse_KnownCity_Succeeds(string name, int expectedId)
    {
        SupportedCity.TryParse(name, out var city).Should().BeTrue();
        city.Id.Should().Be(expectedId);
        city.Name.Should().Be(name.ToLowerInvariant());
    }

    [Fact]
    public void TryParse_UnknownCity_Fails()
    {
        SupportedCity.TryParse("berlin", out _).Should().BeFalse();
    }
}

public class TemperatureReadingTests
{
    [Fact]
    public void Constructor_RoundsTemperatureToTwoDecimals()
    {
        var reading = new TemperatureReading(
            "bratislava",
            12.3456m,
            DateTimeOffset.Parse("2026-02-13T08:55:00Z"),
            DateTimeOffset.Parse("2026-02-13T09:00:00Z"));

        reading.TemperatureC.Should().Be(12.35m);
    }
}
