namespace TripWise.Domain;

public partial class Trip
{
    public static bool IsFixedInRoute(Activity activity) =>
        activity.Place is null
        || activity.Details.BookingStatus is BookingStatus.Booked or BookingStatus.Paid;

    public IReadOnlyList<Activity> RescheduleDay(DateOnly date, IReadOnlyDictionary<Guid, TimeOnly> startTimes)
    {
        if (!Period.Contains(date))
        {
            throw new DomainException("The day must be within the trip dates.", ErrorCodes.DayOutsideTrip);
        }

        var moved = startTimes
            .Select(entry =>
            {
                var activity = FindActivity(entry.Key);

                if (activity.Date != date)
                {
                    throw new DomainException(
                        $"\"{activity.Name}\" is not on {date:yyyy-MM-dd}.",
                        ErrorCodes.ActivityNotOnDay,
                        new Dictionary<string, object> { ["name"] = activity.Name, ["date"] = date.ToString("yyyy-MM-dd") });
                }

                return (Activity: activity, Slot: activity.TimeSlot.StartingAt(entry.Value));
            })
            .ToList();

        var slots = _activities
            .Where(activity => activity.Date == date)
            .Select(activity => (
                Activity: activity,
                Slot: moved.FirstOrDefault(item => item.Activity == activity).Slot ?? activity.TimeSlot))
            .ToList();

        foreach (var (activity, slot) in slots)
        {
            var conflict = slots.FirstOrDefault(other => other.Activity != activity && other.Slot.OverlapsWith(slot));

            if (conflict.Activity is not null)
            {
                throw new ActivityOverlapException(conflict.Activity);
            }
        }

        foreach (var (activity, slot) in moved)
        {
            activity.MoveTo(date, slot);
        }

        return [.. moved.Select(item => item.Activity)];
    }
}
