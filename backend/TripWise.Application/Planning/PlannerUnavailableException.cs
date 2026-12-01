using TripWise.Domain;

namespace TripWise.Application.Planning;

public class PlannerUnavailableException(Exception? innerException = null)
    : ExternalServiceUnavailableException(
        "The AI planner is unavailable right now. Please try again later.",
        innerException,
        ErrorCodes.PlannerUnavailable);
