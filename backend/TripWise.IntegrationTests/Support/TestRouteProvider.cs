using TripWise.Application.Places;
using TripWise.Application.Travel;
using TripWise.Domain;
using TripWise.Infrastructure.Travel;

namespace TripWise.IntegrationTests.Support;

public class TestRouteProvider : IRouteProvider
{
    private readonly FakeRouteProvider _fake = new();

    public bool TransitAvailable { get; set; } = true;

    public void Reset()
    {
        TransitAvailable = true;
    }

    public Task<TravelLeg?> GetLegAsync(GeoPoint from, GeoPoint to, TravelMode mode, CancellationToken cancellationToken = default) =>
        mode == TravelMode.Transit && !TransitAvailable
            ? Task.FromResult<TravelLeg?>(null)
            : _fake.GetLegAsync(from, to, mode, cancellationToken);
}
