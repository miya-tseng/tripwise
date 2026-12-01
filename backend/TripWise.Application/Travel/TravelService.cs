using TripWise.Application.Dtos;
using TripWise.Application.Places;
using TripWise.Domain;

namespace TripWise.Application.Travel;

public class TravelService(ITripRepository repository, IRouteProvider routes)
{
    private const int MaxConcurrentRequests = 4;

    public async Task<IReadOnlyList<TravelLegDto>> GetLegsAsync(Guid tripId, CancellationToken cancellationToken = default)
    {
        var trip = await repository.GetRequiredAsync(tripId, cancellationToken);
        using var throttle = new SemaphoreSlim(MaxConcurrentRequests);

        var legs = trip.ConsecutivePlaces().Select(async pair =>
        {
            await throttle.WaitAsync(cancellationToken);

            try
            {
                return await LegAsync(pair.From, pair.To, cancellationToken);
            }
            finally
            {
                throttle.Release();
            }
        });

        return await Task.WhenAll(legs);
    }

    public async Task SetArrivalModeAsync(Guid tripId, Guid activityId, ArrivalModeDto input, CancellationToken cancellationToken = default)
    {
        var trip = await repository.GetRequiredAsync(tripId, cancellationToken);
        trip.SetArrivalMode(activityId, input.Mode);
        await repository.UpdateAsync(trip, cancellationToken);
    }

    private async Task<TravelLegDto> LegAsync(Activity from, Activity to, CancellationToken cancellationToken)
    {
        var mode = to.ArrivalMode ?? Trip.DefaultTravelMode;
        var origin = PointOf(from.Place!);
        var destination = PointOf(to.Place!);
        var leg = await routes.GetLegAsync(origin, destination, mode, cancellationToken);

        if (leg is null && to.ArrivalMode is null && mode == TravelMode.Transit)
        {
            leg = await routes.GetLegAsync(origin, destination, TravelMode.Walk, cancellationToken);
        }

        var gap = (int)(to.TimeSlot.Start - from.TimeSlot.End).TotalMinutes;
        var duration = leg is null ? 0 : (int)Math.Ceiling(leg.Duration.TotalMinutes);

        return new TravelLegDto
        {
            FromActivityId = from.Id,
            ToActivityId = to.Id,
            Date = to.Date,
            Mode = leg?.Mode ?? mode,
            ModeChosen = to.ArrivalMode is not null,
            Found = leg is not null,
            DistanceMeters = leg?.DistanceMeters ?? 0,
            DurationMinutes = duration,
            Transfers = leg?.Transfers ?? 0,
            GapMinutes = gap,
            NotEnoughTime = leg is not null && gap < duration,
        };
    }

    private static GeoPoint PointOf(Place place) => new(place.Latitude, place.Longitude);
}
