namespace TripWise.Domain;

public partial class Trip
{
    public Activity LinkActivityPlace(Guid activityId, Place place)
    {
        ArgumentNullException.ThrowIfNull(place);

        var activity = FindActivity(activityId);

        if (activity.Place is not null)
        {
            throw new DomainException(
                $"\"{activity.Name}\" already has a place.",
                ErrorCodes.ActivityAlreadyHasPlace,
                new Dictionary<string, object> { ["name"] = activity.Name });
        }

        activity.LinkPlace(place);
        return activity;
    }

    public Activity ReplaceActivityPlace(Guid activityId, Place place)
    {
        ArgumentNullException.ThrowIfNull(place);

        var activity = FindActivity(activityId);
        activity.ReplacePlace(place);
        return activity;
    }
}
