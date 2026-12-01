namespace TripWise.Domain;

public partial class Trip
{
    public const TravelMode DefaultTravelMode = TravelMode.Transit;

    public Activity SetArrivalMode(Guid activityId, TravelMode? mode)
    {
        if (mode is { } value && !Enum.IsDefined(value))
        {
            throw new DomainException("Unknown travel mode.", ErrorCodes.UnknownTravelMode);
        }

        var activity = FindActivity(activityId);
        activity.ChangeArrivalMode(mode);
        return activity;
    }

    public IReadOnlyList<(Activity From, Activity To)> ConsecutivePlaces() =>
        _activities
            .Where(activity => activity.Place is not null)
            .GroupBy(activity => activity.Date)
            .OrderBy(day => day.Key)
            .SelectMany(day =>
            {
                var ordered = day.OrderBy(activity => activity.TimeSlot.Start).ToList();
                return ordered.Zip(ordered.Skip(1));
            })
            .ToList();
}
