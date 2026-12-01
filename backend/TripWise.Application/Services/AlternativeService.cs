using TripWise.Application.Alternatives;
using TripWise.Application.Dtos;
using TripWise.Application.Mappings;
using TripWise.Application.Places;
using TripWise.Domain;

namespace TripWise.Application.Services;

public class AlternativeService(ITripRepository repository, IPlaceSearch placeSearch)
{
    public const int MaxAlternatives = 5;
    public const double SearchRadiusMeters = 2_000;
    public const int CandidatesToRank = 20;

    private static readonly string[] OffLimitsWords = ["禁區", "貴賓室", "Lounge", "airside", "restricted area"];

    public static bool IsOpenToEveryone(Place place) =>
        !OffLimitsWords.Any(word => place.Name.Contains(word, StringComparison.OrdinalIgnoreCase));

    public async Task<IReadOnlyList<AlternativeDto>> FindAsync(
        Guid tripId,
        Guid activityId,
        AlternativeReason reason,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(reason))
        {
            throw new DomainException("Unknown reason.", ErrorCodes.UnknownAlternativeReason);
        }

        var trip = await repository.GetRequiredAsync(tripId, cancellationToken);

        var activity = trip.Activities.FirstOrDefault(item => item.Id == activityId)
            ?? throw new ActivityNotFoundException(activityId);
        var (center, originalPlaceId) = await AnchorAsync(activity, trip, cancellationToken)
            ?? throw new DomainException(
                $"Could not find where \"{activity.Name}\" is. Edit the activity and choose its place.",
                ErrorCodes.ActivityLocationUnknown,
                new Dictionary<string, object> { ["name"] = activity.Name });

        var kinds = AlternativeKinds.For(activity.Details.Category, reason);
        var candidates = await placeSearch.SearchNearbyAsync(
            new NearbySearch(center, SearchRadiusMeters, kinds.IncludedTypes, kinds.ExcludedPrimaryTypes, CandidatesToRank),
            cancellationToken);

        var seenPlaceIds = trip.Activities
            .Select(item => item.Place?.PlaceId)
            .OfType<string>()
            .Append(originalPlaceId ?? string.Empty)
            .ToHashSet(StringComparer.Ordinal);

        return candidates
            .Where(candidate => IsOpenToEveryone(candidate.Place))
            .Where(candidate => seenPlaceIds.Add(candidate.Place.PlaceId))
            .Where(candidate => !candidate.Place.Name.Contains(SearchTextOf(activity.Name), StringComparison.OrdinalIgnoreCase))
            .Select(candidate => (
                Candidate: candidate,
                Open: candidate.OpeningHours?.IsOpenThroughout(
                    activity.Date.DayOfWeek,
                    activity.TimeSlot.Start,
                    activity.TimeSlot.End)))
            .Where(entry => reason != AlternativeReason.Closed || entry.Open != false)
            .OrderBy(entry => entry.Open switch
            {
                true => 0,
                null => 1,
                false => 2,
            })
            .Take(MaxAlternatives)
            .Select(entry => new AlternativeDto
            {
                Place = entry.Candidate.Place.ToDto(),
                DistanceMeters = (int)Math.Round(center.DistanceMetersTo(
                    new GeoPoint(entry.Candidate.Place.Latitude, entry.Candidate.Place.Longitude))),
                Rating = entry.Candidate.Rating,
                RatingCount = entry.Candidate.RatingCount,
                OpenAtActivityTime = entry.Open,
            })
            .ToList();
    }

    public static string SearchTextOf(string activityName)
    {
        var separator = activityName.LastIndexOfAny(['：', ':']);
        var name = separator >= 0 ? activityName[(separator + 1)..] : activityName;
        return string.IsNullOrWhiteSpace(name) ? activityName.Trim() : name.Trim();
    }

    public async Task<GeoPoint?> CenterAsync(Guid tripId, Guid activityId, CancellationToken cancellationToken = default)
    {
        var trip = await repository.GetRequiredAsync(tripId, cancellationToken);
        var activity = trip.Activities.FirstOrDefault(item => item.Id == activityId)
            ?? throw new ActivityNotFoundException(activityId);

        return (await AnchorAsync(activity, trip, cancellationToken))?.Center;
    }

    private async Task<(GeoPoint Center, string? PlaceId)?> AnchorAsync(Activity activity, Trip trip, CancellationToken cancellationToken)
    {
        var previous = trip.Activities
            .Where(item => item.Date == activity.Date && item.TimeSlot.Start < activity.TimeSlot.Start)
            .MaxBy(item => item.TimeSlot.Start);
        var previousPlace = previous?.Place
            ?? (previous is null
                ? trip.StayForNight(activity.Date.AddDays(-1))?.Place
                : await LocateAsync(previous, trip, AreaPoint(trip), cancellationToken));

        if (previousPlace is not null)
        {
            return (PointOf(previousPlace), activity.Place?.PlaceId);
        }

        var own = activity.Place ?? await LocateAsync(activity, trip, AreaPoint(trip), cancellationToken);

        if (own is not null)
        {
            return (PointOf(own), own.PlaceId);
        }

        return AreaPoint(trip) is { } area ? (area, null) : null;
    }

    private async Task<Place?> LocateAsync(Activity activity, Trip trip, GeoPoint? near, CancellationToken cancellationToken)
    {
        var area = trip.Destination?.Name ?? trip.Name;
        var text = SearchTextOf(activity.Name);
        return (near is null || !PlaceLinkService.IsChain(activity) ? null : await placeSearch.FindNearestAsync(text, near, cancellationToken))
            ?? await placeSearch.FindAsync($"{text}, {area}", near, cancellationToken)
            ?? (near is null ? null : await placeSearch.FindAsync(text, near, cancellationToken));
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
