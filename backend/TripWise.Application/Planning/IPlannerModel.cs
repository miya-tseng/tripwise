namespace TripWise.Application.Planning;

public interface IPlannerModel
{
    Task<PlannerModelTurn> NextAsync(PlannerPrompt prompt, CancellationToken cancellationToken = default);
}
