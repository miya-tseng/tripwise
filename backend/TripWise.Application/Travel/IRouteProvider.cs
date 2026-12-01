using TripWise.Application.Places;
using TripWise.Domain;

namespace TripWise.Application.Travel;

public sealed record TravelLeg(TravelMode Mode, int DistanceMeters, TimeSpan Duration, int Transfers = 0);

public interface IRouteProvider
{
    Task<TravelLeg?> GetLegAsync(GeoPoint from, GeoPoint to, TravelMode mode, CancellationToken cancellationToken = default);
}
