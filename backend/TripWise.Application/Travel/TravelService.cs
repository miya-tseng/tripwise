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

        async Task<TravelLegDto> Throttled(Func<Task<TravelLegDto>> leg)
        {
            await throttle.WaitAsync(cancellationToken);

            try
            {
                return await leg();
            }
            finally
            {
                throttle.Release();
            }
        }

        var legs = trip.ConsecutivePlaces()
            .Select(pair => Throttled(() => LegAsync(pair.From, pair.To, cancellationToken)))
            .Concat(StayLegs(trip).Select(leg => Throttled(() => leg(cancellationToken))))
            .ToList();

        return await Task.WhenAll(legs);
    }

    private IEnumerable<Func<CancellationToken, Task<TravelLegDto>>> StayLegs(Trip trip)
    {
        foreach (var day in trip.Activities.Where(activity => activity.Place is not null).GroupBy(activity => activity.Date))
        {
            var ordered = day.OrderBy(activity => activity.TimeSlot.Start).ToList();

            if (trip.StayForNight(day.Key.AddDays(-1)) is { Place: not null } morning)
            {
                var first = ordered[0];
                yield return token => StayLegAsync(morning, first, fromStay: true, token);
            }

            if (trip.StayForNight(day.Key) is { Place: not null } tonight)
            {
                var last = ordered[^1];
                yield return token => StayLegAsync(tonight, last, fromStay: false, token);
            }
        }
    }

    private async Task<TravelLegDto> StayLegAsync(Stay stay, Activity activity, bool fromStay, CancellationToken cancellationToken)
    {
        var mode = fromStay ? activity.ArrivalMode ?? Trip.DefaultTravelMode : Trip.DefaultTravelMode;
        var stayPoint = PointOf(stay.Place!);
        var activityPoint = PointOf(activity.Place!);
        var (origin, destination) = fromStay ? (stayPoint, activityPoint) : (activityPoint, stayPoint);
        var leg = await FindLegAsync(origin, destination, mode, chosen: fromStay && activity.ArrivalMode is not null, cancellationToken);

        return new TravelLegDto
        {
            FromStayId = fromStay ? stay.Id : null,
            FromActivityId = fromStay ? null : activity.Id,
            ToStayId = fromStay ? null : stay.Id,
            ToActivityId = fromStay ? activity.Id : null,
            Date = activity.Date,
            Mode = leg?.Mode ?? mode,
            ModeChosen = fromStay && activity.ArrivalMode is not null,
            Found = leg is not null,
            DistanceMeters = leg?.DistanceMeters ?? 0,
            DurationMinutes = leg is null ? 0 : (int)Math.Ceiling(leg.Duration.TotalMinutes),
        };
    }

    private async Task<TravelLeg?> FindLegAsync(GeoPoint origin, GeoPoint destination, TravelMode mode, bool chosen, CancellationToken cancellationToken)
    {
        var leg = await routes.GetLegAsync(origin, destination, mode, cancellationToken);

        if (leg is null && !chosen && mode == TravelMode.Transit)
        {
            leg = await routes.GetLegAsync(origin, destination, TransitFallback.ModeFor(origin, destination), cancellationToken);
        }

        return leg;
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
        var leg = await FindLegAsync(origin, destination, mode, chosen: to.ArrivalMode is not null, cancellationToken);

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
