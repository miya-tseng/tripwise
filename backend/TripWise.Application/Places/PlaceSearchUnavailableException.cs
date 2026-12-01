using TripWise.Domain;

namespace TripWise.Application.Places;

public class PlaceSearchUnavailableException(Exception? innerException = null)
    : ExternalServiceUnavailableException(
        "Place search is unavailable right now. Please try again later.",
        innerException,
        ErrorCodes.PlaceSearchUnavailable);
