using System.Globalization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using TripWise.Application.Places;
using TripWise.Application.Travel;
using TripWise.Domain;

namespace TripWise.Infrastructure.Travel;

public class CachedRouteProvider(IRouteProvider inner, IMemoryCache cache, IOptions<GoogleRoutesOptions> options) : IRouteProvider
{
    public async Task<TravelLeg?> GetLegAsync(GeoPoint from, GeoPoint to, TravelMode mode, CancellationToken cancellationToken = default)
    {
        var key = string.Create(
            CultureInfo.InvariantCulture,
            $"route:{mode}:{from.Latitude:F5},{from.Longitude:F5}:{to.Latitude:F5},{to.Longitude:F5}");

        if (cache.TryGetValue(key, out TravelLeg? cached))
        {
            return cached;
        }

        var leg = await inner.GetLegAsync(from, to, mode, cancellationToken);
        cache.Set(key, leg, options.Value.CacheDuration);
        return leg;
    }
}
