namespace TripWise.Domain;

public class ActivityNotFoundException(Guid activityId)
    : DomainException(
        $"Activity {activityId} was not found in this trip.",
        ErrorCodes.ActivityNotFound,
        new Dictionary<string, object> { ["id"] = activityId });
