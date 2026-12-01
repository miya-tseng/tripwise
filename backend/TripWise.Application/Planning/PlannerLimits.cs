namespace TripWise.Application.Planning;

public class PlannerLimits
{
    public const string SectionName = "Planner";

    public int RequestsPerMinute { get; set; } = 10;
    public int DailyModelCalls { get; set; } = 300;
}
