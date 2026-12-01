using System.Net.Http.Json;
using Reqnroll;
using TripWise.Application.Alternatives;
using TripWise.Application.Dtos;
using TripWise.Application.Places;
using TripWise.Application.Services;
using TripWise.Domain;
using TripWise.IntegrationTests.Support;

namespace TripWise.IntegrationTests.StepDefinitions;

[Binding]
public class AlternativeStepDefinitions(
    HttpClient client,
    ApiResponse response,
    ScenarioTrip existing,
    TripWiseApiFactory factory)
{
    private List<AlternativeDto>? _alternatives;

    private string ActivitiesUrl => $"/api/trips/{existing.Trip.Id}/activities";

    [Given("the trip has a {word} activity at {string} on {DateOnly} from {TimeOnly} to {TimeOnly}")]
    public Task GivenTheTripHasACategoryActivityAt(string category, string placeId, DateOnly date, TimeOnly start, TimeOnly end) =>
        AddPlaceActivityAsync(category, placeId, date, start, end, notes: null);

    [Given("the trip has a {word} activity at {string} on {DateOnly} from {TimeOnly} to {TimeOnly} with notes {string}")]
    public Task GivenTheTripHasACategoryActivityAtWithNotes(
        string category,
        string placeId,
        DateOnly date,
        TimeOnly start,
        TimeOnly end,
        string notes) =>
        AddPlaceActivityAsync(category, placeId, date, start, end, notes);

    [When("I look for alternatives to {string} because {string}")]
    public async Task WhenILookForAlternatives(string activityName, string reason)
    {
        var activity = await ScheduledActivityAsync(activityName);

        response.Message = await client.GetAsync(
            $"{ActivitiesUrl}/{activity.Id}/alternatives?reason={Uri.EscapeDataString(reason)}");
    }

    [When("I look for alternatives to an unknown activity")]
    public async Task WhenILookForAlternativesToAnUnknownActivity()
    {
        response.Message = await client.GetAsync($"{ActivitiesUrl}/{Guid.NewGuid()}/alternatives?reason=Closed");
    }

    [When("I replace the place of {string} with {string}")]
    public async Task WhenIReplaceThePlaceOf(string activityName, string placeId)
    {
        var activity = await ScheduledActivityAsync(activityName);

        response.Message = await client.PutAsJsonAsync(
            $"{ActivitiesUrl}/{activity.Id}/place",
            new ReplaceActivityPlaceDto { PlaceId = placeId });
    }

    [When("I replace the place of an unknown activity with {string}")]
    public async Task WhenIReplaceThePlaceOfAnUnknownActivity(string placeId)
    {
        response.Message = await client.PutAsJsonAsync(
            $"{ActivitiesUrl}/{Guid.NewGuid()}/place",
            new ReplaceActivityPlaceDto { PlaceId = placeId });
    }

    [When("I ask where to search around {string}")]
    public async Task WhenIAskWhereToSearchAround(string name)
    {
        var schedule = (await client.GetFromJsonAsync<ScheduleDto>($"/api/trips/{existing.Trip.Id}/schedule", ApiJson.Options))!;
        var activity = schedule.Days.SelectMany(day => day.Activities).Single(item => item.Name == name);
        response.Message = await client.GetAsync($"/api/trips/{existing.Trip.Id}/activities/{activity.Id}/alternatives/center");
    }

    [Then("the search starts at {double}, {double}")]
    public async Task ThenTheSearchStartsAt(double latitude, double longitude)
    {
        var center = await response.Message.Content.ReadFromJsonAsync<GeoPoint>(ApiJson.Options);

        Assert.That(center, Is.EqualTo(new GeoPoint(latitude, longitude)));
    }

    [Then("the alternatives are {string}")]
    public async Task ThenTheAlternativesAre(string names)
    {
        var alternatives = await ReadAlternativesAsync();

        Assert.That(
            alternatives.Select(alternative => alternative.Place.Name),
            Is.EqualTo(names.Split(',', StringSplitOptions.TrimEntries)));
    }

    [Then("the alternatives do not include {string}")]
    public async Task ThenTheAlternativesDoNotInclude(string name)
    {
        var alternatives = await ReadAlternativesAsync();

        Assert.That(alternatives, Is.Not.Empty);
        Assert.That(alternatives.Select(alternative => alternative.Place.Name), Has.No.Member(name));
    }

    [Then("every alternative has a distance, a rating and a Google Maps link")]
    public async Task ThenEveryAlternativeHasDetails()
    {
        var alternatives = await ReadAlternativesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(alternatives, Is.Not.Empty);
            Assert.That(alternatives.Select(alternative => alternative.DistanceMeters), Is.All.InRange(1, (int)AlternativeService.SearchRadiusMeters));
            Assert.That(alternatives.Select(alternative => alternative.Rating), Is.All.InRange(1.0, 5.0));
            Assert.That(alternatives.Select(alternative => alternative.RatingCount), Is.All.GreaterThan(0));
            Assert.That(alternatives.Select(alternative => alternative.Place.GoogleMapsUri), Is.All.StartsWith("https://"));
            Assert.That(alternatives.Select(alternative => alternative.Place.PlaceId), Is.Unique);
        });
    }

    [Then("the alternative {string} is about {int} meters away")]
    public async Task ThenTheAlternativeIsAboutMetersAway(string name, int meters)
    {
        var alternative = (await ReadAlternativesAsync()).Single(item => item.Place.Name == name);

        Assert.That(alternative.DistanceMeters, Is.InRange(meters - 10, meters + 10));
    }

    [Then("the alternative {string} has unknown opening hours")]
    public async Task ThenTheAlternativeHasUnknownOpeningHours(string name)
    {
        var alternative = (await ReadAlternativesAsync()).Single(item => item.Place.Name == name);

        Assert.That(alternative.OpenAtActivityTime, Is.Null);
    }

    [Then("every alternative is open at the time of the activity")]
    public async Task ThenEveryAlternativeIsOpen()
    {
        var alternatives = await ReadAlternativesAsync();

        Assert.That(alternatives.Select(alternative => alternative.OpenAtActivityTime), Is.All.True);
    }

    [Then("the nearby search asked for {string} without outdoor places")]
    public void ThenTheNearbySearchAskedFor(string types)
    {
        var search = factory.PlaceSearch.NearbySearches.Single();

        Assert.Multiple(() =>
        {
            Assert.That(search.IncludedTypes, Is.EqualTo(types.Split(',', StringSplitOptions.TrimEntries)));
            Assert.That(search.ExcludedPrimaryTypes, Is.EquivalentTo(AlternativeKinds.OutdoorTypes));
            Assert.That(search.RadiusMeters, Is.EqualTo(AlternativeService.SearchRadiusMeters));
        });
    }

    [Then("{string} is a {word} activity on {DateOnly} from {TimeOnly} to {TimeOnly} with notes {string} in the schedule")]
    public async Task ThenTheActivityIsUnchangedApartFromItsPlace(
        string name,
        string category,
        DateOnly date,
        TimeOnly start,
        TimeOnly end,
        string notes)
    {
        var activity = await ScheduledActivityAsync(name);

        Assert.Multiple(() =>
        {
            Assert.That(activity.Category, Is.EqualTo(Enum.Parse<ActivityCategory>(category)));
            Assert.That(activity.Date, Is.EqualTo(date));
            Assert.That(activity.StartTime, Is.EqualTo(start));
            Assert.That(activity.EndTime, Is.EqualTo(end));
            Assert.That(activity.Notes, Is.EqualTo(notes));
        });
    }

    private async Task AddPlaceActivityAsync(
        string category,
        string placeId,
        DateOnly date,
        TimeOnly start,
        TimeOnly end,
        string? notes)
    {
        var created = await client.PostAsJsonAsync(ActivitiesUrl, new SaveActivityDto
        {
            Name = string.Empty,
            Date = date,
            StartTime = start,
            EndTime = end,
            PlaceId = placeId,
            Category = Enum.Parse<ActivityCategory>(category),
            Notes = notes,
        });
        created.EnsureSuccessStatusCode();
    }

    private async Task<ActivityDto> ScheduledActivityAsync(string name)
    {
        var schedule = (await client.GetFromJsonAsync<ScheduleDto>($"/api/trips/{existing.Trip.Id}/schedule", ApiJson.Options))!;
        return schedule.Days.SelectMany(day => day.Activities).Single(activity => activity.Name == name);
    }

    private async Task<List<AlternativeDto>> ReadAlternativesAsync() =>
        _alternatives ??= (await response.Message.Content.ReadFromJsonAsync<List<AlternativeDto>>(ApiJson.Options))!;
}
