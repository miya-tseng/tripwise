namespace TripWise.Domain;

public class ActivityOverlapException(Activity conflictingActivity)
    : DomainException(
        $"The activity overlaps with \"{conflictingActivity.Name}\" " +
        $"({conflictingActivity.TimeSlot.Start:HH\\:mm}-{conflictingActivity.TimeSlot.End:HH\\:mm}) " +
        $"on {conflictingActivity.Date:yyyy-MM-dd}.",
        ErrorCodes.ActivityOverlap,
        new Dictionary<string, object>
        {
            ["name"] = conflictingActivity.Name,
            ["start"] = conflictingActivity.TimeSlot.Start.ToString("HH\\:mm"),
            ["end"] = conflictingActivity.TimeSlot.End.ToString("HH\\:mm"),
            ["date"] = conflictingActivity.Date.ToString("yyyy-MM-dd"),
        });
