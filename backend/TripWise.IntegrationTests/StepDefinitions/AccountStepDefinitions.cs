using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using TripWise.Api.Access;
using TripWise.Application.Dtos;
using TripWise.Domain;
using TripWise.Infrastructure.Data;
using TripWise.IntegrationTests.Support;

namespace TripWise.IntegrationTests.StepDefinitions;

[Binding]
public sealed class AccountStepDefinitions(
    ApiResponse response,
    ScenarioTrip existing,
    TripWiseApiFactory factory) : IDisposable
{
    private readonly HttpClient _browser = factory.CreateClient();
    private string _email = string.Empty;

    public void Dispose() => _browser.Dispose();

    [Given("I registered as {string} with a new email and the password {string}")]
    public async Task GivenIRegistered(string name, string password)
    {
        await WhenIRegister(name, password);
        response.Message.EnsureSuccessStatusCode();
    }

    [When("I register as {string} with a new email and the password {string}")]
    public async Task WhenIRegister(string name, string password)
    {
        _email = $"traveler-{Guid.NewGuid():N}@example.test";
        response.Message = await _browser.PostAsJsonAsync("/api/auth/register", new RegisterDto { Email = _email, Password = password, Name = name });
    }

    [When("I register again with the same email")]
    public async Task WhenIRegisterAgain()
    {
        using var other = factory.CreateClient();
        response.Message = await other.PostAsJsonAsync("/api/auth/register", new RegisterDto { Email = _email, Password = "another-long-1", Name = "Someone" });
    }

    [Given("I signed out")]
    [When("I sign out")]
    public async Task WhenISignOut()
    {
        response.Message = await _browser.PostAsync("/api/auth/logout", null);
    }

    [When("I sign in with the password {string}")]
    public async Task WhenISignIn(string password)
    {
        response.Message = await _browser.PostAsJsonAsync("/api/auth/login", new LoginDto { Email = _email, Password = password });
    }

    [Then("I am signed in as {string}")]
    public async Task ThenIAmSignedInAs(string name)
    {
        var me = await _browser.GetFromJsonAsync<MeDto>("/api/auth/me", ApiJson.Options);

        Assert.That(me!.Name, Is.EqualTo(name));
        Assert.That(me.Email, Is.EqualTo(_email));
    }

    [Then("I am signed out")]
    public async Task ThenIAmSignedOut()
    {
        Assert.That((await _browser.GetAsync("/api/auth/me")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [When("a signed-out visitor lists the trips")]
    public async Task WhenASignedOutVisitorListsTheTrips()
    {
        response.Message = await _browser.GetAsync("/api/trips");
    }

    [When("I ask which sign-in providers there are")]
    public async Task WhenIAskWhichSignInProvidersThereAre()
    {
        response.Message = await _browser.GetAsync("/api/auth/providers");
    }

    [Then("Google sign-in is not offered")]
    public async Task ThenGoogleSignInIsNotOffered()
    {
        var providers = await response.Message.Content.ReadFromJsonAsync<AuthProvidersDto>(ApiJson.Options);
        Assert.That(providers!.Google, Is.False);
    }

    [When("another traveler gets the trip")]
    public async Task WhenAnotherTravelerGetsTheTrip()
    {
        using var other = OtherTraveler();
        response.Message = await other.GetAsync($"/api/trips/{existing.Trip.Id}");
    }

    [Then("another traveler does not see the trip in their list")]
    public async Task ThenAnotherTravelerDoesNotSeeTheTripInTheirList()
    {
        using var other = OtherTraveler();
        var trips = await other.GetFromJsonAsync<List<TripDto>>("/api/trips", ApiJson.Options);
        Assert.That(trips!.Select(trip => trip.Id), Has.No.Member(existing.Trip.Id));
    }

    private HttpClient OtherTraveler()
    {
        var other = factory.CreateClient();
        other.DefaultRequestHeaders.Add(TestAuthHandler.Header, Guid.NewGuid().ToString());
        other.DefaultRequestHeaders.Add(TestClientAddressStartupFilter.Header, TestClientAddressStartupFilter.NewAddress());
        return other;
    }
}
