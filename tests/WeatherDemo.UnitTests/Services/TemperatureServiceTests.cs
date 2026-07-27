using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using WeatherDemo.Application.Abstractions;
using WeatherDemo.Application.Services;
using WeatherDemo.Domain.Exceptions;
using WeatherDemo.Domain.Temperatures;
using WeatherDemo.Infrastructure.Persistence;

namespace WeatherDemo.UnitTests.Services;

public class TemperatureServiceTests
{
    [Fact]
    public async Task GetTemperatureAsync_UnknownCity_Throws()
    {
        var store = Substitute.For<ITemperatureStore>();
        var sut = new TemperatureService(store, NullLogger<TemperatureService>.Instance);

        var act = () => sut.GetTemperatureAsync("berlin", CancellationToken.None);

        await act.Should().ThrowAsync<CityNotSupportedException>();
    }

    [Fact]
    public async Task GetTemperatureAsync_NoCachedValue_ThrowsUnavailable()
    {
        var store = Substitute.For<ITemperatureStore>();
        store.GetAsync("bratislava", Arg.Any<CancellationToken>()).Returns((TemperatureReading?)null);
        var sut = new TemperatureService(store, NullLogger<TemperatureService>.Instance);

        var act = () => sut.GetTemperatureAsync("bratislava", CancellationToken.None);

        await act.Should().ThrowAsync<TemperatureUnavailableException>();
    }

    [Fact]
    public async Task GetTemperatureAsync_ReturnsCachedReading()
    {
        var reading = new TemperatureReading(
            "bratislava",
            12.30m,
            DateTimeOffset.Parse("2026-02-13T08:55:00Z"),
            DateTimeOffset.Parse("2026-02-13T09:00:00Z"));

        var store = Substitute.For<ITemperatureStore>();
        store.GetAsync("bratislava", Arg.Any<CancellationToken>()).Returns(reading);
        var sut = new TemperatureService(store, NullLogger<TemperatureService>.Instance);

        var result = await sut.GetTemperatureAsync("bratislava", CancellationToken.None);

        result.City.Should().Be("bratislava");
        result.TemperatureC.Should().Be(12.30m);
        result.MeasuredAtUtc.Should().Be(reading.MeasuredAtUtc);
    }
}

public class TemperatureRefreshServiceTests
{
    [Fact]
    public async Task RefreshAllAsync_WhenWeatherApiFails_KeepsLastKnownValue()
    {
        var time = new FakeTimeProvider(DateTimeOffset.Parse("2026-07-19T10:00:00Z"));
        var store = new InMemoryTemperatureStore(NullLogger<InMemoryTemperatureStore>.Instance);
        var existing = new TemperatureReading(
            "bratislava",
            11.11m,
            DateTimeOffset.Parse("2026-07-18T16:00:00Z"),
            DateTimeOffset.Parse("2026-07-18T16:00:00Z"));
        store.Seed(existing);

        var client = Substitute.For<IWeatherApiClient>();
        client.GetTemperatureAsync(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((TemperatureReading?)null);

        var sut = new TemperatureRefreshService(
            client,
            store,
            new InMemoryRefreshLock(),
            time,
            NullLogger<TemperatureRefreshService>.Instance);

        await sut.RefreshAllAsync(CancellationToken.None);

        var kept = await store.GetAsync("bratislava", CancellationToken.None);
        kept!.TemperatureC.Should().Be(11.11m);
    }

    [Fact]
    public async Task RefreshAllAsync_WhenWeatherApiSucceeds_UpdatesStore()
    {
        var time = new FakeTimeProvider(DateTimeOffset.Parse("2026-07-19T10:00:00Z"));
        var store = new InMemoryTemperatureStore(NullLogger<InMemoryTemperatureStore>.Instance);
        var client = Substitute.For<IWeatherApiClient>();

        client.GetTemperatureAsync(1, "bratislava", Arg.Any<CancellationToken>())
            .Returns(new TemperatureReading(
                "bratislava",
                13.37m,
                DateTimeOffset.Parse("2026-07-19T09:00:00Z"),
                time.GetUtcNow()));

        client.GetTemperatureAsync(Arg.Is<int>(id => id != 1), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((TemperatureReading?)null);

        var sut = new TemperatureRefreshService(
            client,
            store,
            new InMemoryRefreshLock(),
            time,
            NullLogger<TemperatureRefreshService>.Instance);

        await sut.RefreshAllAsync(CancellationToken.None);

        var updated = await store.GetAsync("bratislava", CancellationToken.None);
        updated!.TemperatureC.Should().Be(13.37m);
    }

    [Fact]
    public async Task RefreshAllAsync_WhenLockNotAcquired_DoesNotCallWeatherApi()
    {
        var lockStub = Substitute.For<IRefreshLock>();
        lockStub.TryAcquireAsync(Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>())
            .Returns((IAsyncDisposable?)null);

        var client = Substitute.For<IWeatherApiClient>();
        var store = Substitute.For<ITemperatureStore>();

        var sut = new TemperatureRefreshService(
            client,
            store,
            lockStub,
            TimeProvider.System,
            NullLogger<TemperatureRefreshService>.Instance);

        await sut.RefreshAllAsync(CancellationToken.None);

        await client.DidNotReceiveWithAnyArgs()
            .GetTemperatureAsync(default, default!, default);
    }
}
