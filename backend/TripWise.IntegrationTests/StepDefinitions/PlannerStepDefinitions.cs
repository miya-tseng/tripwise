using System.Net.Http.Json;
using Reqnroll;
using TripWise.Application.Dtos;
using TripWise.Application.Planning;
using TripWise.IntegrationTests.Support;

namespace TripWise.IntegrationTests.StepDefinitions;

[Binding]
public class PlannerStepDefinitions(
    HttpClient client,
    ApiResponse response,
    ScenarioTrip existing,
    TripWiseApiFactory factory)
{
    private readonly List<PlannerMessageDto> _history = [];
    private PlanReplyDto? _reply;
    private TripDto? _created;
    private int _tripCount;

    private string PlannerUrl => $"/api/trips/{existing.Trip.Id}/planner";

    [Given("I asked the planner {string}")]
    public async Task GivenIAskedThePlanner(string message)
    {
        await WhenIAskThePlanner(message);
        response.Message.EnsureSuccessStatusCode();
    }

    [Given("I asked the trip planner {string}")]
    public async Task GivenIAskedTheTripPlanner(string message)
    {
        await WhenIAskTheTripPlanner(message);
        response.Message.EnsureSuccessStatusCode();
    }

    [Given("the planner is unavailable")]
    public void GivenThePlannerIsUnavailable()
    {
        factory.Planner.Available = false;
    }

    [When("I ask the planner {string} on the {string} page")]
    public Task WhenIAskThePlannerOnThePage(string message, string page) =>
        WhenIAskThePlanner(message, Enum.Parse<PlannerPage>(page));

    [When("I ask the trip planner {string} on the {string} page")]
    public Task WhenIAskTheTripPlannerOnThePage(string message, string page) =>
        WhenIAskTheTripPlanner(message, Enum.Parse<PlannerPage>(page));

    [Then("the planner was told {string}")]
    public void ThenThePlannerWasTold(string text)
    {
        Assert.That(factory.Planner.Prompts[^1].Instructions, Does.Contain(text));
    }

    [Then("a planner tool said {string}")]
    public void ThenAPlannerToolSaid(string text)
    {
        var results = factory.Planner.Prompts[^1].Messages
            .OfType<ToolResults>()
            .SelectMany(message => message.Results)
            .Select(result => result.Message);

        Assert.That(results, Has.Some.Contains(text));
    }

    [When("I ask the planner {string} {int} times")]
    public async Task WhenIAskThePlannerTimes(string message, int times)
    {
        for (var attempt = 0; attempt < times; attempt++)
        {
            _history.Clear();
            await WhenIAskThePlanner(message);
        }
    }

    [Given("the planner can make {int} more model calls today")]
    public void GivenThePlannerCanMakeMoreModelCallsToday(int calls)
    {
        factory.ResetPlannerBudget(calls);
    }

    [When("I ask the planner {string}")]
    public Task WhenIAskThePlanner(string message) => WhenIAskThePlanner(message, null);

    private async Task WhenIAskThePlanner(string message, PlannerPage? page)
    {
        response.Message = await client.PostAsJsonAsync($"{PlannerUrl}/messages", new PlanRequestDto
        {
            Message = message,
            Page = page,
            History = [.. _history],
            Changes = _reply?.Changes ?? [],
        });

        if (!response.Message.IsSuccessStatusCode)
        {
            return;
        }

        _reply = await response.Message.Content.ReadFromJsonAsync<PlanReplyDto>(ApiJson.Options);
        _history.Add(new PlannerMessageDto { Role = PlannerRole.User, Text = message });
        _history.Add(new PlannerMessageDto { Role = PlannerRole.Assistant, Text = _reply!.Message });
    }

    [When("I ask the trip planner {string}")]
    public Task WhenIAskTheTripPlanner(string message) => WhenIAskTheTripPlanner(message, null);

    private async Task WhenIAskTheTripPlanner(string message, PlannerPage? page)
    {
        response.Message = await client.PostAsJsonAsync("/api/planner/messages", new PlanRequestDto
        {
            Message = message,
            Page = page,
            History = [.. _history],
            Trip = _reply?.Trip,
            Changes = _reply?.Changes ?? [],
        });

        if (!response.Message.IsSuccessStatusCode)
        {
            return;
        }

        _reply = await response.Message.Content.ReadFromJsonAsync<PlanReplyDto>(ApiJson.Options);
        _history.Add(new PlannerMessageDto { Role = PlannerRole.User, Text = message });
        _history.Add(new PlannerMessageDto { Role = PlannerRole.Assistant, Text = _reply!.Message });
    }

    [When("I create the proposed trip")]
    public async Task WhenICreateTheProposedTrip()
    {
        response.Message = await client.PostAsJsonAsync("/api/planner/trips", new ApplyNewTripPlanDto
        {
            Trip = _reply!.Trip,
            Changes = _reply.Changes,
        });

        if (response.Message.IsSuccessStatusCode)
        {
            _created = await response.Message.Content.ReadFromJsonAsync<TripDto>(ApiJson.Options);
            existing.Trip = _created!;
        }
    }

    [When("I create a planned trip {string} from {DateOnly} to {DateOnly}")]
    public async Task WhenICreateATrip(string name, DateOnly start, DateOnly end)
    {
        response.Message = await client.PostAsJsonAsync("/api/planner/trips", new ApplyNewTripPlanDto
        {
            Trip = new PlanTripDto { Name = name, StartDate = start, EndDate = end },
        });
    }

    [Then("the planner proposes the trip {string} to {string} from {DateOnly} to {DateOnly}")]
    public void ThenThePlannerProposesTheTrip(string name, string placeId, DateOnly start, DateOnly end)
    {
        var trip = _reply!.Trip!;

        Assert.Multiple(() =>
        {
            Assert.That(trip.Name, Is.EqualTo(name));
            Assert.That(trip.Destination?.PlaceId, Is.EqualTo(placeId));
            Assert.That(trip.StartDate, Is.EqualTo(start));
            Assert.That(trip.EndDate, Is.EqualTo(end));
        });
    }

    [Then("the planner proposes no trip")]
    public void ThenThePlannerProposesNoTrip()
    {
        Assert.That(_reply!.Trip, Is.Null);
        Assert.That(_reply.Changes, Is.Empty);
    }

    [Given("I counted the trips")]
    public async Task GivenICountedTheTrips()
    {
        _tripCount = await TripCountAsync();
    }

    [Then("no trip was created")]
    public async Task ThenNoTripWasCreated()
    {
        Assert.That(await TripCountAsync(), Is.EqualTo(_tripCount));
    }

    [Then("the created trip {string} is from {DateOnly} to {DateOnly} in {string}")]
    public void ThenTheCreatedTripIs(string name, DateOnly start, DateOnly end, string destination)
    {
        Assert.Multiple(() =>
        {
            Assert.That(_created!.Name, Is.EqualTo(name));
            Assert.That(_created.StartDate, Is.EqualTo(start));
            Assert.That(_created.EndDate, Is.EqualTo(end));
            Assert.That(_created.Destination?.Name, Is.EqualTo(destination));
        });
    }

    [Then("the created trip has the activities {string}")]
    public async Task ThenTheCreatedTripHasTheActivities(string names)
    {
        await ThenTheTripHasOnlyTheActivities(names);
    }

    [When("I ask the planner about an unknown trip")]
    public async Task WhenIAskThePlannerAboutAnUnknownTrip()
    {
        response.Message = await client.PostAsJsonAsync(
            $"/api/trips/{Guid.NewGuid()}/planner/messages",
            new PlanRequestDto { Message = "Hi" });
    }

    [When("I apply the proposal")]
    public async Task WhenIApplyTheProposal()
    {
        response.Message = await client.PostAsJsonAsync(
            $"{PlannerUrl}/apply",
            new ApplyPlanDto { Changes = _reply!.Changes });
    }

    [When("I apply an activity {string} on {DateOnly} from {TimeOnly} to {TimeOnly}")]
    public async Task WhenIApplyAnActivity(string name, DateOnly date, TimeOnly start, TimeOnly end)
    {
        response.Message = await client.PostAsJsonAsync($"{PlannerUrl}/apply", new ApplyPlanDto
        {
            Changes =
            [
                new PlanChangeDto
                {
                    Kind = PlanChangeKind.Add,
                    Ref = "new-1",
                    Name = name,
                    Date = date,
                    StartTime = start,
                    EndTime = end,
                },
            ],
        });
    }

    [Then("the planner replies {string}")]
    public void ThenThePlannerReplies(string message)
    {
        Assert.That(_reply!.Message, Is.EqualTo(message));
    }

    [Then("the planner proposes {string}")]
    public void ThenThePlannerProposes(string expected)
    {
        var changes = _reply!.Changes.Select(change =>
            $"{change.Kind} {change.Name} {change.Date:yyyy-MM-dd} {change.StartTime:HH\\:mm}-{change.EndTime:HH\\:mm}");

        Assert.That(string.Join(", ", changes), Is.EqualTo(expected));
    }

    [Then("the planner proposes nothing")]
    public void ThenThePlannerProposesNothing()
    {
        Assert.That(_reply!.Changes, Is.Empty);
    }

    [Then("the proposed {string} is the real place {string}")]
    public void ThenTheProposedIsTheRealPlace(string name, string placeId)
    {
        var change = _reply!.Changes.Single(item => item.Name == name);

        Assert.That(change.Place?.PlaceId, Is.EqualTo(placeId));
        Assert.That(change.Place?.Address, Is.Not.Empty);
    }

    [Then("the planner was given the conversation {string}")]
    public void ThenThePlannerWasGivenTheConversation(string expected)
    {
        var messages = factory.Planner.Prompts[^1].Messages
            .Select(message => message switch
            {
                UserMessage user => $"User: {user.Text}",
                ModelMessage model => $"Assistant: {model.Text}",
                _ => message.GetType().Name,
            })
            .TakeWhile(text => text.StartsWith("User") || text.StartsWith("Assistant"));

        Assert.That(string.Join(" | ", messages), Is.EqualTo(expected));
    }

    [Then("the trip has only the activities {string}")]
    public async Task ThenTheTripHasOnlyTheActivities(string names)
    {
        var activities = await ActivitiesAsync();

        Assert.That(
            activities.Select(activity => activity.Name),
            Is.EquivalentTo(names.Split(", ")));
    }

    [Then("the trip has no activities")]
    public async Task ThenTheTripHasNoActivities()
    {
        Assert.That(await ActivitiesAsync(), Is.Empty);
    }

    [Then("the activity {string} is on {DateOnly} from {TimeOnly} to {TimeOnly}")]
    public async Task ThenTheActivityIsOn(string name, DateOnly date, TimeOnly start, TimeOnly end)
    {
        var activity = (await ActivitiesAsync()).Single(item => item.Name == name);

        Assert.Multiple(() =>
        {
            Assert.That(activity.Date, Is.EqualTo(date));
            Assert.That(activity.StartTime, Is.EqualTo(start));
            Assert.That(activity.EndTime, Is.EqualTo(end));
        });
    }

    [Then("the activity {string} is on {DateOnly} from {TimeOnly} to {TimeOnly} at the place {string}")]
    public async Task ThenTheActivityIsOnAtThePlace(string name, DateOnly date, TimeOnly start, TimeOnly end, string placeId)
    {
        await ThenTheActivityIsOn(name, date, start, end);
        var activity = (await ActivitiesAsync()).Single(item => item.Name == name);

        Assert.That(activity.Place?.PlaceId, Is.EqualTo(placeId));
    }

    private async Task<int> TripCountAsync() =>
        (await client.GetFromJsonAsync<List<TripDto>>("/api/trips", ApiJson.Options))!.Count;

    private async Task<List<ActivityDto>> ActivitiesAsync()
    {
        var schedule = (await client.GetFromJsonAsync<ScheduleDto>(
            $"/api/trips/{existing.Trip.Id}/schedule",
            ApiJson.Options))!;

        return schedule.Days.SelectMany(day => day.Activities).ToList();
    }
}
