using TripWise.Application.Dtos;
using TripWise.Application.Mappings;
using TripWise.Application.Places;
using TripWise.Domain;

namespace TripWise.Application.Planning;

public sealed class PlannerSession
{
    private PlannerSession(bool isNewTrip, PlanDraft? draft, PlanTripDto? newTrip, GeoPoint? near)
    {
        IsNewTrip = isNewTrip;
        Draft = draft;
        NewTrip = newTrip;
        Near = near;
    }

    public bool IsNewTrip { get; }
    public PlanDraft? Draft { get; private set; }
    public PlanTripDto? NewTrip { get; private set; }
    public GeoPoint? Near { get; private set; }

    public static PlannerSession ForTrip(Trip trip, IEnumerable<PlanChangeDto> changes) =>
        new(false, new PlanDraft(trip, changes), null, NearOf(trip));

    public static PlannerSession ForNewTrip(PlanTripDto? trip, IReadOnlyCollection<PlanChangeDto> changes)
    {
        var session = new PlannerSession(true, null, null, null);

        if (trip is not null)
        {
            session.ProposeTrip(trip, changes);
        }
        else if (changes.Count > 0)
        {
            throw new DomainException("Changes need a trip.");
        }

        return session;
    }

    public PlanDraft RequireDraft() =>
        Draft ?? throw new DomainException("There is no trip yet. Call create_trip first with the destination and dates.");

    public PlannerSnapshot? Snapshot() => Draft?.Snapshot();

    public PlanTripDto ProposeTrip(PlanTripDto trip) => ProposeTrip(trip, Draft?.Changes ?? []);

    private PlanTripDto ProposeTrip(PlanTripDto trip, IEnumerable<PlanChangeDto> changes)
    {
        if (!IsNewTrip)
        {
            throw new DomainException("This chat already belongs to a trip.");
        }

        var destination = trip.Destination?.ToPlace();
        var draft = new PlanDraft(Trip.Create(trip.Name, trip.StartDate, trip.EndDate, destination), changes);

        Draft = draft;
        NewTrip = trip;
        Near = destination is null ? null : new GeoPoint(destination.Latitude, destination.Longitude);
        return trip;
    }

    private static GeoPoint? NearOf(Trip trip)
    {
        var place = trip.Destination
            ?? trip.Activities.Select(activity => activity.Place).FirstOrDefault(place => place is not null)
            ?? trip.Stays.Select(stay => stay.Place).FirstOrDefault(place => place is not null);

        return place is null ? null : new GeoPoint(place.Latitude, place.Longitude);
    }
}
