using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TripWise.Application.Places;
using TripWise.Domain;
using TripWise.Infrastructure.Places;
using TripWise.Infrastructure.Travel;
using TripWise.IntegrationTests.Support;

namespace TripWise.IntegrationTests.Travel;

public class GoogleRouteProviderTests
{
    private static readonly GeoPoint SensoJi = new(35.714765, 139.796655);
    private static readonly GeoPoint Skytree = new(35.710063, 139.8107);

    private StubHttpHandler _handler = null!;
    private GoogleRouteProvider _provider = null!;

    [SetUp]
    public void SetUp()
    {
        _handler = new StubHttpHandler();
        var routesOptions = new GoogleRoutesOptions();
        _provider = new GoogleRouteProvider(
            new HttpClient(_handler) { BaseAddress = routesOptions.BaseUrl },
            Options.Create(new GooglePlacesOptions { ApiKey = "routes-key" }),
            NullLogger<GoogleRouteProvider>.Instance);
    }

    [TearDown]
    public void TearDown() => _handler.Dispose();

    [Test]
    public async Task GetLegAsync_AsksRoutesForTheModeBetweenTheTwoPoints()
    {
        _handler.RespondAlways(HttpStatusCode.OK, """{"routes":[{"duration":"725s","distanceMeters":1800}]}""");

        await _provider.GetLegAsync(SensoJi, Skytree, TravelMode.Walk);

        var request = _handler.Requests.Single();
        var body = JsonDocument.Parse(request.Body!).RootElement;
        Assert.Multiple(() =>
        {
            Assert.That(request.Uri, Is.EqualTo("https://routes.googleapis.com/directions/v2:computeRoutes"));
            Assert.That(request.Headers["X-Goog-Api-Key"], Is.EqualTo("routes-key"));
            Assert.That(request.Headers["X-Goog-FieldMask"], Does.Contain("routes.duration"));
            Assert.That(body.GetProperty("travelMode").GetString(), Is.EqualTo("WALK"));
            Assert.That(body.GetProperty("origin").GetProperty("location").GetProperty("latLng").GetProperty("latitude").GetDouble(), Is.EqualTo(SensoJi.Latitude));
            Assert.That(body.GetProperty("destination").GetProperty("location").GetProperty("latLng").GetProperty("longitude").GetDouble(), Is.EqualTo(Skytree.Longitude));
        });
    }

    [Test]
    public async Task GetLegAsync_ReadsTheDurationDistanceAndTransfers()
    {
        _handler.RespondAlways(HttpStatusCode.OK, """
            {"routes":[{"duration":"1500s","distanceMeters":7200,"legs":[{"steps":[
              {"travelMode":"WALK"},{"travelMode":"TRANSIT"},{"travelMode":"WALK"},{"travelMode":"TRANSIT"},{"travelMode":"WALK"}
            ]}]}]}
            """);

        var leg = await _provider.GetLegAsync(SensoJi, Skytree, TravelMode.Transit);

        Assert.That(leg, Is.EqualTo(new Application.Travel.TravelLeg(TravelMode.Transit, 7200, TimeSpan.FromSeconds(1500), 1)));
    }

    [Test]
    public async Task GetLegAsync_WithoutARoute_ReturnsNothing()
    {
        _handler.RespondAlways(HttpStatusCode.OK, "{}");

        Assert.That(await _provider.GetLegAsync(SensoJi, Skytree, TravelMode.Transit), Is.Null);
    }

    [TestCase(HttpStatusCode.Forbidden)]
    [TestCase(HttpStatusCode.InternalServerError)]
    public async Task GetLegAsync_WhenRoutesFails_ReturnsNothing(HttpStatusCode status)
    {
        _handler.RespondAlways(status, "{}");

        Assert.That(await _provider.GetLegAsync(SensoJi, Skytree, TravelMode.Drive), Is.Null);
    }

    [Test]
    public async Task GetLegAsync_WhenRoutesCannotBeReached_ReturnsNothing()
    {
        _handler.ThrowAlways(new HttpRequestException("offline"));

        Assert.That(await _provider.GetLegAsync(SensoJi, Skytree, TravelMode.Drive), Is.Null);
    }

    [Test]
    public async Task CachedRouteProvider_AsksOnceForTheSameLeg()
    {
        _handler.RespondAlways(HttpStatusCode.OK, """{"routes":[{"duration":"600s","distanceMeters":900}]}""");
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var cached = new CachedRouteProvider(_provider, cache, Options.Create(new GoogleRoutesOptions()));

        await cached.GetLegAsync(SensoJi, Skytree, TravelMode.Walk);
        var second = await cached.GetLegAsync(SensoJi, Skytree, TravelMode.Walk);
        await cached.GetLegAsync(SensoJi, Skytree, TravelMode.Drive);

        Assert.That(_handler.Requests, Has.Count.EqualTo(2));
        Assert.That(second!.Duration, Is.EqualTo(TimeSpan.FromMinutes(10)));
    }
}
