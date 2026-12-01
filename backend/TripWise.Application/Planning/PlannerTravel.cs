using TripWise.Application.Places;
using TripWise.Application.Travel;
using TripWise.Domain;

namespace TripWise.Application.Planning;

public class PlannerTravel(IRouteProvider routes)
{
    public async Task<string> DescribeAsync(PlanDraft draft, PlannedActivity activity, CancellationToken cancellationToken)
    {
        var stops = PlacesOn(draft, activity.Date);
        var index = stops.FindIndex(stop => stop.Ref == activity.Ref);

        if (index < 0)
        {
            return string.Empty;
        }

        var sentences = new List<string>();
        var current = stops[index];

        if (index > 0)
        {
            var connection = await ConnectAsync(stops[index - 1], current, cancellationToken);
            sentences.Add($"Travel from {connection.From.Activity.Name}: {Describe(connection)}");
        }
        else if (draft.StayBefore(activity.Date) is { Place: not null } stay)
        {
            var mode = current.Activity.ArrivalMode ?? Trip.DefaultTravelMode;
            var leg = await FindLegAsync(PointOf(stay.Place), PointOf(current.Activity.Place!), mode, current.Activity.ArrivalMode is not null, cancellationToken);
            var name = string.IsNullOrWhiteSpace(stay.Name) ? "the hotel" : stay.Name;
            sentences.Add(leg is null
                ? $"Travel from {name} (last night's stay): no route found {ModeText(mode)}."
                : $"Travel from {name} (last night's stay): {Minutes(leg)} min {ModeText(leg.Mode)}.");
        }

        if (index < stops.Count - 1)
        {
            var connection = await ConnectAsync(current, stops[index + 1], cancellationToken);
            sentences.Add($"Travel to {connection.To.Activity.Name}: {Describe(connection)}");
        }

        return string.Join(" ", sentences);
    }

    public async Task<IReadOnlyDictionary<string, string>> TightConnectionsAsync(PlanDraft draft, CancellationToken cancellationToken)
    {
        var tight = new Dictionary<string, string>();

        foreach (var date in draft.ChangedDays())
        {
            var stops = PlacesOn(draft, date);

            for (var index = 1; index < stops.Count; index++)
            {
                var connection = await ConnectAsync(stops[index - 1], stops[index], cancellationToken);

                if (connection.NotEnoughTime)
                {
                    tight[connection.To.Ref] =
                        $"NOT ENOUGH TIME from {connection.From.Activity.Name}: {connection.TravelMinutes} min {ModeText(connection.Mode)}, {connection.GapMinutes} min gap";
                }
            }
        }

        return tight;
    }

    private static List<PlannedStop> PlacesOn(PlanDraft draft, DateOnly date) =>
        draft.StopsOn(date).Where(stop => stop.Activity.Place is not null).ToList();

    private async Task<Connection> ConnectAsync(PlannedStop from, PlannedStop to, CancellationToken cancellationToken)
    {
        var mode = to.Activity.ArrivalMode ?? Trip.DefaultTravelMode;
        var leg = await FindLegAsync(PointOf(from.Activity.Place!), PointOf(to.Activity.Place!), mode, to.Activity.ArrivalMode is not null, cancellationToken);
        var gap = (int)(to.Activity.TimeSlot.Start - from.Activity.TimeSlot.End).TotalMinutes;

        return new Connection(from, to, leg?.Mode ?? mode, leg is not null, leg is null ? 0 : Minutes(leg), gap);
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

    private static string Describe(Connection connection)
    {
        if (!connection.Found)
        {
            return $"no route found {ModeText(connection.Mode)}.";
        }

        var travel = $"{connection.TravelMinutes} min {ModeText(connection.Mode)}";

        return connection.NotEnoughTime
            ? $"{travel}, but only {connection.GapMinutes} min between them, not enough time."
            : $"{travel}, {connection.GapMinutes} min between them.";
    }

    private static string ModeText(TravelMode mode) => mode switch
    {
        TravelMode.Walk => "on foot",
        TravelMode.Drive => "by car",
        _ => "by transit",
    };

    private static int Minutes(TravelLeg leg) => (int)Math.Ceiling(leg.Duration.TotalMinutes);

    private static GeoPoint PointOf(Place place) => new(place.Latitude, place.Longitude);

    private sealed record Connection(PlannedStop From, PlannedStop To, TravelMode Mode, bool Found, int TravelMinutes, int GapMinutes)
    {
        public bool NotEnoughTime => Found && GapMinutes < TravelMinutes;
    }
}
