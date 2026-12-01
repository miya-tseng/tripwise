using System.Globalization;
using System.Net.Http.Json;
using Reqnroll;
using TripWise.Application.Dtos;
using TripWise.IntegrationTests.Support;

namespace TripWise.IntegrationTests.StepDefinitions;

[Binding]
public class BestRouteStepDefinitions(HttpClient client, ApiResponse response, ScenarioTrip existing)
{
    private BestRouteDto? _route;
    private Dictionary<Guid, TimeOnly> _before = [];

    private string TripUrl => $"/api/trips/{existing.Trip.Id}";

    [Given("I asked for the best route on {DateOnly}")]
    public async Task GivenIAskedForTheBestRouteOn(DateOnly date)
    {
        await WhenIAskForTheBestRouteOn(date);
        response.Message.EnsureSuccessStatusCode();
    }

    [When("I ask for the best route on {DateOnly}")]
    public async Task WhenIAskForTheBestRouteOn(DateOnly date)
    {
        _before = (await ActivitiesAsync()).ToDictionary(activity => activity.Id, activity => activity.StartTime);
        response.Message = await client.PostAsync($"{TripUrl}/days/{date:yyyy-MM-dd}/best-route", null);

        if (response.Message.IsSuccessStatusCode)
        {
            _route = await response.Message.Content.ReadFromJsonAsync<BestRouteDto>(ApiJson.Options);
        }
    }

    [Given("I applied the best route")]
    public async Task GivenIAppliedTheBestRoute()
    {
        await WhenIApplyTheBestRoute();
        response.Message.EnsureSuccessStatusCode();
    }

    [When("I apply the best route")]
    public Task WhenIApplyTheBestRoute() =>
        SetTimesAsync(_route!.Date, _route.Activities.ToDictionary(activity => activity.ActivityId, activity => activity.StartTime));

    [When("I undo the best route")]
    public Task WhenIUndoTheBestRoute() => SetTimesAsync(_route!.Date, _before);

    [When("I set the times on {DateOnly} to {string}")]
    public async Task WhenISetTheTimesOnTo(DateOnly date, string times)
    {
        var activities = await ActivitiesAsync();
        var startTimes = times.Split(", ").Select(entry =>
        {
            var space = entry.LastIndexOf(' ');
            var name = entry[..space];
            var time = TimeOnly.ParseExact(entry[(space + 1)..], "HH:mm", CultureInfo.InvariantCulture);
            return (activities.Single(activity => activity.Name == name).Id, time);
        });

        await SetTimesAsync(date, startTimes.ToDictionary(item => item.Id, item => item.time));
    }

    [Then("the best route is shorter and visits {string}")]
    public void ThenTheBestRouteIsShorterAndVisits(string names)
    {
        Assert.Multiple(() =>
        {
            Assert.That(_route!.Outcome, Is.EqualTo(BestRouteOutcome.Shorter));
            Assert.That(_route.SavedMinutes, Is.GreaterThan(0));
            Assert.That(string.Join(", ", _route.Activities.Select(activity => activity.Name)), Is.EqualTo(names));
            Assert.That(_route.Activities[0].StartTime, Is.EqualTo(new TimeOnly(9, 0)));
        });
    }

    [Then("the best route keeps {string} from {TimeOnly} to {TimeOnly}")]
    public void ThenTheBestRouteKeepsFromTo(string name, TimeOnly start, TimeOnly end)
    {
        var activity = _route!.Activities.Single(item => item.Name == name);

        Assert.Multiple(() =>
        {
            Assert.That(activity.StartTime, Is.EqualTo(start));
            Assert.That(activity.EndTime, Is.EqualTo(end));
            Assert.That(activity.Fixed, Is.True);
            Assert.That(activity.Moved, Is.False);
        });
    }

    [Then("the day {DateOnly} is ordered {string}")]
    public async Task ThenTheDayIsOrdered(DateOnly date, string names)
    {
        var activities = (await ActivitiesAsync())
            .Where(activity => activity.Date == date)
            .OrderBy(activity => activity.StartTime);

        Assert.That(string.Join(", ", activities.Select(activity => activity.Name)), Is.EqualTo(names));
    }

    private async Task SetTimesAsync(DateOnly date, IReadOnlyDictionary<Guid, TimeOnly> startTimes)
    {
        response.Message = await client.PutAsJsonAsync($"{TripUrl}/days/{date:yyyy-MM-dd}/times", new DayTimesDto
        {
            StartTimes = [.. startTimes.Select(entry => new ActivityStartDto { ActivityId = entry.Key, StartTime = entry.Value })],
        }, ApiJson.Options);
    }

    private async Task<List<ActivityDto>> ActivitiesAsync()
    {
        var schedule = (await client.GetFromJsonAsync<ScheduleDto>($"{TripUrl}/schedule", ApiJson.Options))!;
        return schedule.Days.SelectMany(day => day.Activities).ToList();
    }
}
