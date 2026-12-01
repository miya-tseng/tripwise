using TripWise.Domain;

namespace TripWise.Application.Planning;

public class PlannerLimitReachedException()
    : DomainException("The AI planner has reached today's limit. Please try again tomorrow.", ErrorCodes.PlannerLimitReached);
