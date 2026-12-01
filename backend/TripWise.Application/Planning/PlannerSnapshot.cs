using TripWise.Domain;

namespace TripWise.Application.Planning;

public sealed record PlannedActivity(
    string Ref,
    string Name,
    DateOnly Date,
    TimeOnly StartTime,
    TimeOnly EndTime,
    bool IsProposed);

public sealed record PlannedStop(string Ref, Activity Activity);

public sealed record PlannedStay(string Name, DateOnly CheckIn, DateOnly CheckOut);

public sealed record PlannerSnapshot(
    string TripName,
    string? Destination,
    DateOnly StartDate,
    DateOnly EndDate,
    IReadOnlyList<PlannedActivity> Activities,
    IReadOnlyList<PlannedStay> Stays);
