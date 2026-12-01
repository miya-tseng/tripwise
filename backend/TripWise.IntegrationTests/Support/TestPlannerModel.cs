using TripWise.Application.Planning;
using TripWise.Infrastructure.Planning;

namespace TripWise.IntegrationTests.Support;

public class TestPlannerModel : IPlannerModel
{
    private readonly FakePlannerModel _fake = new(TimeProvider.System);

    public bool Available { get; set; } = true;
    public List<PlannerPrompt> Prompts { get; } = [];

    public void Reset()
    {
        Available = true;
        Prompts.Clear();
    }

    public Task<PlannerModelTurn> NextAsync(PlannerPrompt prompt, CancellationToken cancellationToken = default)
    {
        Prompts.Add(prompt);

        if (!Available)
        {
            throw new PlannerUnavailableException();
        }

        return _fake.NextAsync(prompt, cancellationToken);
    }
}
