using TripWise.Application.Places;
using TripWise.Application.Travel;
using TripWise.Domain;

namespace TripWise.Infrastructure.Travel;

public class FakeRouteProvider : IRouteProvider
{
    private const double EarthRadiusMeters = 6_371_000;
    private const double DetourFactor = 1.3;

    public Task<TravelLeg?> GetLegAsync(GeoPoint from, GeoPoint to, TravelMode mode, CancellationToken cancellationToken = default)
    {
        var meters = (int)Math.Round(StraightLineMeters(from, to) * DetourFactor);
        var kilometers = meters / 1000.0;

        var leg = mode switch
        {
            TravelMode.Walk => new TravelLeg(mode, meters, TimeSpan.FromHours(kilometers / 4.8)),
            TravelMode.Drive => new TravelLeg(mode, meters, TimeSpan.FromMinutes(3) + TimeSpan.FromHours(kilometers / 25)),
            _ => new TravelLeg(mode, meters, TimeSpan.FromMinutes(6) + TimeSpan.FromHours(kilometers / 18), kilometers > 5 ? 1 : 0),
        };

        return Task.FromResult<TravelLeg?>(leg);
    }

    private static double StraightLineMeters(GeoPoint from, GeoPoint to)
    {
        static double Radians(double degrees) => degrees * Math.PI / 180;

        var latitude = Radians(to.Latitude - from.Latitude);
        var longitude = Radians(to.Longitude - from.Longitude);
        var a = Math.Pow(Math.Sin(latitude / 2), 2)
            + Math.Cos(Radians(from.Latitude)) * Math.Cos(Radians(to.Latitude)) * Math.Pow(Math.Sin(longitude / 2), 2);

        return 2 * EarthRadiusMeters * Math.Asin(Math.Sqrt(a));
    }
}
