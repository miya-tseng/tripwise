using TripWise.Application.Dtos;
using TripWise.Application.Places;
using TripWise.Domain;

namespace TripWise.Application.Travel;

public class BestRouteService(ITripRepository repository, IRouteProvider routes)
{
    private const double WalkingMetersPerMinute = 80;
    private const double DetourFactor = 1.3;
    private static readonly TimeSpan Step = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan LatestEnd = new(23, 55, 0);

    public async Task<BestRouteDto> ProposeAsync(Guid tripId, DateOnly date, CancellationToken cancellationToken = default)
    {
        var trip = await repository.GetRequiredAsync(tripId, cancellationToken);

        if (!trip.Period.Contains(date))
        {
            throw new DomainException("The day must be within the trip dates.", ErrorCodes.DayOutsideTrip);
        }

        var day = trip.Activities.Where(activity => activity.Date == date).OrderBy(activity => activity.TimeSlot.Start).ToList();
        var movable = day.Where(activity => !Trip.IsFixedInRoute(activity)).ToList();
        var start = PointOf(trip.StayForNight(date.AddDays(-1))?.Place);
        var end = PointOf(trip.StayForNight(date)?.Place);
        var current = await TravelMinutesAsync(day, start, end, cancellationToken);
        var unchanged = day.ToDictionary(activity => activity.Id, activity => activity.TimeSlot.Start);

        if (movable.Count < 2)
        {
            return Result(date, BestRouteOutcome.TooFewPlaces, day, unchanged, current, current);
        }

        var order = RouteOrder.Shortest([.. movable.Select(activity => PointOf(activity.Place)!)], start, end);
        var ordered = order.Select(index => movable[index]).ToList();
        var startTimes = await RetimeAsync(ordered, day, cancellationToken);

        if (startTimes is null)
        {
            return Result(date, BestRouteOutcome.DoesNotFit, day, unchanged, current, current);
        }

        var times = day.ToDictionary(
            activity => activity.Id,
            activity => startTimes.TryGetValue(activity.Id, out var time) ? time : activity.TimeSlot.Start);
        var proposedDay = day.OrderBy(activity => times[activity.Id]).ToList();
        var proposed = await TravelMinutesAsync(proposedDay, start, end, cancellationToken);
        var changed = day.Any(activity => times[activity.Id] != activity.TimeSlot.Start);

        return !changed || proposed >= current
            ? Result(date, BestRouteOutcome.AlreadyBest, day, unchanged, current, current)
            : Result(date, BestRouteOutcome.Shorter, proposedDay, times, current, proposed);
    }

    public async Task SetTimesAsync(Guid tripId, DateOnly date, DayTimesDto input, CancellationToken cancellationToken = default)
    {
        var trip = await repository.GetRequiredAsync(tripId, cancellationToken);
        trip.RescheduleDay(date, input.StartTimes.ToDictionary(item => item.ActivityId, item => item.StartTime));
        await repository.UpdateAsync(trip, cancellationToken);
    }

    private async Task<Dictionary<Guid, TimeOnly>?> RetimeAsync(
        IReadOnlyList<Activity> ordered,
        IReadOnlyList<Activity> day,
        CancellationToken cancellationToken)
    {
        var fixedActivities = day.Where(Trip.IsFixedInRoute).ToList();
        var startTimes = new Dictionary<Guid, TimeOnly>();
        var cursor = ordered.Min(activity => activity.TimeSlot.Start).ToTimeSpan();
        Activity? previous = null;

        foreach (var activity in ordered)
        {
            var duration = activity.TimeSlot.Duration;
            var start = previous is null
                ? cursor
                : cursor + RoundUp(await LegMinutesAsync(previous, activity, cancellationToken));

            while (fixedActivities.FirstOrDefault(other => Overlaps(other.TimeSlot, start, start + duration)) is { } clash)
            {
                start = clash.TimeSlot.End.ToTimeSpan()
                    + (clash.Place is null ? TimeSpan.Zero : RoundUp(await LegMinutesAsync(clash, activity, cancellationToken)));
            }

            if (start + duration > LatestEnd)
            {
                return null;
            }

            startTimes[activity.Id] = TimeOnly.FromTimeSpan(start);
            cursor = start + duration;
            previous = activity;
        }

        return startTimes;
    }

    private async Task<int> TravelMinutesAsync(
        IReadOnlyList<Activity> sequence,
        GeoPoint? start,
        GeoPoint? end,
        CancellationToken cancellationToken)
    {
        var places = sequence.Where(activity => activity.Place is not null).ToList();
        var total = 0;

        for (var index = 1; index < places.Count; index++)
        {
            total += await LegMinutesAsync(places[index - 1], places[index], cancellationToken);
        }

        if (places.Count > 0 && start is not null)
        {
            total += await MinutesAsync(start, PointOf(places[0].Place)!, Trip.DefaultTravelMode, cancellationToken);
        }

        if (places.Count > 0 && end is not null)
        {
            total += await MinutesAsync(PointOf(places[^1].Place)!, end, Trip.DefaultTravelMode, cancellationToken);
        }

        return total;
    }

    private Task<int> LegMinutesAsync(Activity from, Activity to, CancellationToken cancellationToken) =>
        MinutesAsync(PointOf(from.Place)!, PointOf(to.Place)!, to.ArrivalMode ?? Trip.DefaultTravelMode, cancellationToken);

    private async Task<int> MinutesAsync(GeoPoint from, GeoPoint to, TravelMode mode, CancellationToken cancellationToken)
    {
        var leg = await routes.GetLegAsync(from, to, mode, cancellationToken);

        if (leg is null && mode == TravelMode.Transit)
        {
            leg = await routes.GetLegAsync(from, to, TransitFallback.ModeFor(from, to), cancellationToken);
        }

        return leg is null
            ? (int)Math.Ceiling(RouteOrder.Meters(from, to) * DetourFactor / WalkingMetersPerMinute)
            : (int)Math.Ceiling(leg.Duration.TotalMinutes);
    }

    private static TimeSpan RoundUp(int minutes) =>
        TimeSpan.FromMinutes(Math.Ceiling(minutes / Step.TotalMinutes) * Step.TotalMinutes);

    private static bool Overlaps(TimeSlot slot, TimeSpan start, TimeSpan end) =>
        slot.Start.ToTimeSpan() < end && start < slot.End.ToTimeSpan();

    private static GeoPoint? PointOf(Place? place) => place is null ? null : new GeoPoint(place.Latitude, place.Longitude);

    private static BestRouteDto Result(
        DateOnly date,
        BestRouteOutcome outcome,
        IReadOnlyList<Activity> sequence,
        IReadOnlyDictionary<Guid, TimeOnly> times,
        int current,
        int proposed) => new()
    {
        Date = date,
        Outcome = outcome,
        CurrentTravelMinutes = current,
        ProposedTravelMinutes = proposed,
        SavedMinutes = current - proposed,
        Activities = [.. sequence.Select(activity => new RoutedActivityDto
        {
            ActivityId = activity.Id,
            Name = activity.Name,
            StartTime = times[activity.Id],
            EndTime = times[activity.Id].Add(activity.TimeSlot.Duration),
            Fixed = Trip.IsFixedInRoute(activity),
            Moved = times[activity.Id] != activity.TimeSlot.Start,
        })],
    };
}
