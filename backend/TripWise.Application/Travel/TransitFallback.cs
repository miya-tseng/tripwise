using TripWise.Application.Places;
using TripWise.Domain;

namespace TripWise.Application.Travel;

public static class TransitFallback
{
    public const double MaxWalkingMeters = 2000;

    public static TravelMode ModeFor(GeoPoint from, GeoPoint to) =>
        RouteOrder.Meters(from, to) <= MaxWalkingMeters ? TravelMode.Walk : TravelMode.Drive;
}
