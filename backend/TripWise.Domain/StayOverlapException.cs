namespace TripWise.Domain;

public class StayOverlapException(Stay conflictingStay)
    : DomainException(
        $"These nights overlap with \"{conflictingStay.Name}\" " +
        $"({conflictingStay.CheckIn:yyyy-MM-dd} to {conflictingStay.CheckOut:yyyy-MM-dd}).",
        ErrorCodes.StayOverlap,
        new Dictionary<string, object>
        {
            ["name"] = conflictingStay.Name,
            ["checkIn"] = conflictingStay.CheckIn.ToString("yyyy-MM-dd"),
            ["checkOut"] = conflictingStay.CheckOut.ToString("yyyy-MM-dd"),
        });
