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
    private readonly HttpClient _browser = Browser(factory);
    private string _email = string.Empty;
    private string _unknownEmail = string.Empty;

    private static HttpClient Browser(TripWiseApiFactory factory)
    {
        var browser = factory.CreateClient();
        browser.DefaultRequestHeaders.Add(TestClientAddressStartupFilter.Header, TestClientAddressStartupFilter.NewAddress());
        return browser;
    }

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

    [Given("I asked to reset my password")]
    [When("I ask to reset my password")]
    public async Task WhenIAskToResetMyPassword()
    {
        response.Message = await _browser.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordDto { Email = _email, Locale = "en" });
    }

    [When("I ask to reset my password {int} times")]
    public async Task WhenIAskToResetMyPasswordTimes(int times)
    {
        for (var attempt = 0; attempt < times; attempt++)
        {
            await WhenIAskToResetMyPassword();
        }
    }

    [Then("I get {int} reset emails")]
    public void ThenIGetResetEmails(int count)
    {
        Assert.That(factory.Mail.SentTo(_email), Has.Count.EqualTo(count));
    }

    [Then("I get an email with a reset link")]
    public void ThenIGetAnEmailWithAResetLink()
    {
        var link = ResetLink();
        Assert.That(link.AbsolutePath, Is.EqualTo("/reset-password"));
        Assert.That(factory.Mail.SentTo(_email).Single().Subject, Is.EqualTo("Reset your TripWise password"));
    }

    [Given("I reset my password to {string} from the link")]
    public async Task GivenIResetMyPasswordFromTheLink(string password)
    {
        await WhenIOpenTheResetLinkAndChooseThePassword(password);
        response.Message.EnsureSuccessStatusCode();
    }

    [When("I open the reset link and choose the password {string}")]
    public async Task WhenIOpenTheResetLinkAndChooseThePassword(string password)
    {
        var query = System.Web.HttpUtility.ParseQueryString(ResetLink().Query);
        response.Message = await _browser.PostAsJsonAsync("/api/auth/reset-password", new ResetPasswordDto
        {
            UserId = Guid.Parse(query["user"]!),
            Token = query["token"]!,
            Password = password,
        });
    }

    [When("I choose the password {string} with a made-up reset link")]
    public async Task WhenIChooseThePasswordWithAMadeUpResetLink(string password)
    {
        var me = await _browser.GetFromJsonAsync<MeDto>("/api/auth/me", ApiJson.Options);
        await _browser.PostAsync("/api/auth/logout", null);
        response.Message = await _browser.PostAsJsonAsync("/api/auth/reset-password", new ResetPasswordDto
        {
            UserId = me!.Id,
            Token = "bWFkZS11cA",
            Password = password,
        });
    }

    [When("someone asks to reset the password of an unknown email")]
    public async Task WhenSomeoneAsksToResetAnUnknownEmail()
    {
        _unknownEmail = $"nobody-{Guid.NewGuid():N}@example.test";
        response.Message = await _browser.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordDto { Email = _unknownEmail });
    }

    [Then("no email is sent to it")]
    public void ThenNoEmailIsSentToIt()
    {
        Assert.That(factory.Mail.SentTo(_unknownEmail), Is.Empty);
    }

    private Uri ResetLink()
    {
        var body = factory.Mail.SentTo(_email).Last().Body;
        var link = body.Split('\n').Select(line => line.Trim()).Single(line => line.StartsWith("http", StringComparison.Ordinal));
        return new Uri(link);
    }

    private HttpClient OtherTraveler()
    {
        var other = factory.CreateClient();
        other.DefaultRequestHeaders.Add(TestAuthHandler.Header, Guid.NewGuid().ToString());
        other.DefaultRequestHeaders.Add(TestClientAddressStartupFilter.Header, TestClientAddressStartupFilter.NewAddress());
        return other;
    }
}
