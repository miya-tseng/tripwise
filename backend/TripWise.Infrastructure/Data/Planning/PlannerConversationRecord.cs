namespace TripWise.Infrastructure.Data.Planning;

public class PlannerConversationRecord
{
    public const string NewTripScope = "new-trip";

    public string Scope { get; set; } = string.Empty;
    public Guid? TripId { get; set; }
    public string Messages { get; set; } = "[]";
    public DateTimeOffset UpdatedAt { get; set; }

    public static string ScopeOf(Guid userId, Guid? tripId) => $"{userId}:{tripId?.ToString() ?? NewTripScope}";
}
