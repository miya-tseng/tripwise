using System.Net.Http.Json;
using Reqnroll;
using TripWise.Application.Dtos;
using TripWise.Domain;
using TripWise.IntegrationTests.Support;

namespace TripWise.IntegrationTests.StepDefinitions;

[Binding]
public class PlaceLinkStepDefinitions(HttpClient client, ApiResponse response, ScenarioTrip existing)
{
    private LinkedPlacesDto? _result;

    [Given("the trip has a {word} activity {string} without a place on {DateOnly} from {TimeOnly} to {TimeOnly}")]
    public async Task GivenTheTripHasAnActivityWithoutAPlace(string category, string name, DateOnly date, TimeOnly start, TimeOnly end)
    {
        var created = await client.PostAsJsonAsync($"/api/trips/{existing.Trip.Id}/activities", new SaveActivityDto
        {
            Name = name,
            Date = date,
            StartTime = start,
            EndTime = end,
            Category = Enum.Parse<ActivityCategory>(category),
        }, ApiJson.Options);
        created.EnsureSuccessStatusCode();
    }

    [When("I find the places of the activities")]
    public async Task WhenIFindThePlacesOfTheActivities()
    {
        response.Message = await client.PostAsync($"/api/trips/{existing.Trip.Id}/activities/link-places", null);

        if (response.Message.IsSuccessStatusCode)
        {
            _result = await response.Message.Content.ReadFromJsonAsync<LinkedPlacesDto>(ApiJson.Options);
        }
    }

    [Then("the activities {string} are linked to {string}")]
    public async Task ThenTheActivitiesAreLinkedTo(string name, string placeName)
    {
        var schedule = (await client.GetFromJsonAsync<ScheduleDto>($"/api/trips/{existing.Trip.Id}/schedule", ApiJson.Options))!;
        var activity = schedule.Days.SelectMany(day => day.Activities).Single(item => item.Name == name);

        Assert.That(activity.Place?.Name, Is.EqualTo(placeName));
        Assert.That(_result!.Linked.Select(item => item.ActivityName), Does.Contain(name));
    }

    [Then("{string} could not be found")]
    public void ThenCouldNotBeFound(string name)
    {
        Assert.That(_result!.NotFound, Does.Contain(name));
    }

    [Then("no activity was linked")]
    public void ThenNoActivityWasLinked()
    {
        Assert.That(_result!.Linked, Is.Empty);
        Assert.That(_result.NotFound, Is.Empty);
    }
}
