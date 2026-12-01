using TripWise.Application.Dtos;
using TripWise.Application.Mappings;
using TripWise.Application.Places;
using TripWise.Domain;

namespace TripWise.Application.Services;

public class PlaceLinkService(ITripRepository repository, IPlaceSearch placeSearch)
{
    public const double MaxMetersFromTheTrip = 150_000;

    public static bool IsChain(Activity activity) =>
        activity.Details.Category is ActivityCategory.Food or ActivityCategory.Shopping;

    public static bool NeedsPlace(Activity activity) =>
        activity.Place is null && activity.Details.Category != ActivityCategory.Other;

    public async Task<LinkedPlacesDto> LinkMissingAsync(Guid tripId, CancellationToken cancellationToken = default)
    {
        var trip = await repository.GetRequiredAsync(tripId, cancellationToken);
        var area = trip.Destination?.Name ?? trip.Name;
        var result = new LinkedPlacesDto();
        var ordered = trip.Activities.OrderBy(activity => activity.Date).ThenBy(activity => activity.TimeSlot.Start).ToList();

        foreach (var activity in ordered.Where(NeedsPlace))
        {
            var near = PreviousPoint(ordered, activity, trip) ?? AreaPoint(trip);
            var text = AlternativeService.SearchTextOf(activity.Name);
            var place = (near is null || !IsChain(activity) ? null : await placeSearch.FindNearestAsync(text, near, cancellationToken))
                ?? await placeSearch.FindAsync($"{text}, {area}", near, cancellationToken)
                ?? (near is null ? null : await placeSearch.FindAsync(text, near, cancellationToken));

            if (place is null || (near is not null && near.DistanceMetersTo(PointOf(place)) > MaxMetersFromTheTrip))
            {
                result.NotFound.Add(activity.Name);
                continue;
            }

            trip.LinkActivityPlace(activity.Id, place);
            result.Linked.Add(new LinkedPlaceDto { ActivityId = activity.Id, ActivityName = activity.Name, Place = place.ToDto() });
        }

        if (result.Linked.Count > 0)
        {
            await repository.UpdateAsync(trip, cancellationToken);
        }

        return result;
    }

    private static GeoPoint? PreviousPoint(List<Activity> ordered, Activity activity, Trip trip)
    {
        var index = ordered.IndexOf(activity);

        for (var previous = index - 1; previous >= 0; previous--)
        {
            if (ordered[previous].Date != activity.Date)
            {
                break;
            }

            if (ordered[previous].Place is { } place)
            {
                return PointOf(place);
            }
        }

        if (trip.StayForNight(activity.Date.AddDays(-1))?.Place is { } hotel)
        {
            return PointOf(hotel);
        }

        for (var previous = index - 1; previous >= 0; previous--)
        {
            if (ordered[previous].Place is { } place)
            {
                return PointOf(place);
            }
        }

        return null;
    }

    private static GeoPoint? AreaPoint(Trip trip)
    {
        var places = trip.Activities.Select(item => item.Place).OfType<Place>().ToList();

        if (places.Count > 0)
        {
            return new GeoPoint(places.Average(place => place.Latitude), places.Average(place => place.Longitude));
        }

        return trip.Destination is { } destination ? PointOf(destination) : null;
    }

    private static GeoPoint PointOf(Place place) => new(place.Latitude, place.Longitude);
}
