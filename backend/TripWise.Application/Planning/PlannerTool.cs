namespace TripWise.Application.Planning;

public enum PlannerParameterType
{
    String,
    Number,
}

public sealed record PlannerParameter(
    string Name,
    PlannerParameterType Type,
    string Description,
    bool Required = true,
    IReadOnlyList<string>? Values = null);

public sealed record PlannerTool(string Name, string Description, IReadOnlyList<PlannerParameter> Parameters);
