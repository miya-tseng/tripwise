using System.Net.Http.Json;
using Reqnroll;
using TripWise.Application.Dtos;
using TripWise.Domain;
using TripWise.IntegrationTests.Support;

namespace TripWise.IntegrationTests.StepDefinitions;

[Binding]
public class TravelStepDefinitions(
    HttpClient client,
    ApiResponse response,
    ScenarioTrip existing,
    TripWiseApiFactory factory)
{
    private string TripUrl => $"/api/trips/{existing.Trip.Id}";

    [Given("public transport routes are not available")]
    public void GivenPublicTransportRoutesAreNotAvailable()
    {
        factory.Routes.TransitAvailable = false;
    }

    [Given("the trip has a stay at the place {string} from {DateOnly} to {DateOnly}")]
    public async Task GivenTheTripHasAStayAtThePlace(string placeId, DateOnly checkIn, DateOnly checkOut)
    {
        var created = await client.PostAsJsonAsync($"{TripUrl}/stays", new SaveStayDto
        {
            Name = string.Empty,
            CheckIn = checkIn,
            CheckOut = checkOut,
            PlaceId = placeId,
        }, ApiJson.Options);
        created.EnsureSuccessStatusCode();
    }

    [When("I get the travel between places")]
    public async Task WhenIGetTheTravelBetweenPlaces()
    {
        response.Message = await client.GetAsync($"{TripUrl}/travel");
    }

    [When("I get the travel of an unknown trip")]
    public async Task WhenIGetTheTravelOfAnUnknownTrip()
    {
        response.Message = await client.GetAsync($"/api/trips/{Guid.NewGuid()}/travel");
    }

    [Given("I chose to get to {string} by {string}")]
    public async Task GivenIChoseToGetToBy(string name, string mode)
    {
        await WhenIChooseToGetToBy(name, mode);
        response.Message.EnsureSuccessStatusCode();
    }

    [When("I choose to get to {string} by {string}")]
    public async Task WhenIChooseToGetToBy(string name, string mode)
    {
        await SetModeAsync(await ActivityIdAsync(name), Enum.Parse<TravelMode>(mode));
    }

    [When("I choose to get to {string} by default")]
    public async Task WhenIChooseToGetToByDefault(string name)
    {
        await SetModeAsync(await ActivityIdAsync(name), null);
    }

    [When("I choose to get to an unknown activity by {string}")]
    public async Task WhenIChooseToGetToAnUnknownActivityBy(string mode)
    {
        await SetModeAsync(Guid.NewGuid(), Enum.Parse<TravelMode>(mode));
    }

    [Then("the travel is {string}")]
    public async Task ThenTheTravelIs(string expected)
    {
        var legs = (await client.GetFromJsonAsync<List<TravelLegDto>>($"{TripUrl}/travel", ApiJson.Options))!;
        var activities = await ActivitiesAsync();
        var schedule = (await client.GetFromJsonAsync<ScheduleDto>($"{TripUrl}/schedule", ApiJson.Options))!;
        var names = activities.ToDictionary(activity => activity.Id, activity => activity.Name);

        foreach (var stay in schedule.Stays)
        {
            names[stay.Id] = stay.Name;
        }

        var described = legs
            .OrderBy(leg => leg.Date)
            .ThenBy(leg => leg.FromStayId is null ? 1 : 0)
            .ThenBy(leg => leg.ToStayId is null ? 0 : 1)
            .Select(leg =>
            $"{names[(leg.FromActivityId ?? leg.FromStayId)!.Value]} → {names[(leg.ToActivityId ?? leg.ToStayId)!.Value]}: {leg.Mode}{(leg.ModeChosen ? " (chosen)" : string.Empty)} " +
            $"{leg.DurationMinutes} min, {leg.DistanceMeters} m, gap {leg.GapMinutes} min" +
            (leg.NotEnoughTime ? ", not enough time" : string.Empty));

        Assert.That(string.Join(" | ", described), Is.EqualTo(expected));
    }

    private async Task SetModeAsync(Guid activityId, TravelMode? mode)
    {
        response.Message = await client.PutAsJsonAsync(
            $"{TripUrl}/activities/{activityId}/arrival-mode",
            new ArrivalModeDto { Mode = mode },
            ApiJson.Options);
    }

    private async Task<Guid> ActivityIdAsync(string name) =>
        (await ActivitiesAsync()).Single(activity => activity.Name == name).Id;

    private async Task<List<ActivityDto>> ActivitiesAsync()
    {
        var schedule = (await client.GetFromJsonAsync<ScheduleDto>($"{TripUrl}/schedule", ApiJson.Options))!;
        return schedule.Days.SelectMany(day => day.Activities).ToList();
    }
}
