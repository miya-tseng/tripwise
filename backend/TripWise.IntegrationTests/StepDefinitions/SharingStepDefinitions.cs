using System.Net;
using System.Net.Http.Json;
using Reqnroll;
using TripWise.Application.Dtos;
using TripWise.Domain;
using TripWise.IntegrationTests.Support;

namespace TripWise.IntegrationTests.StepDefinitions;

[Binding]
public sealed class SharingStepDefinitions(
    HttpClient client,
    ApiResponse response,
    ScenarioTrip existing,
    TripWiseApiFactory factory) : IDisposable
{
    private readonly Guid _friendId = Guid.NewGuid();
    private HttpClient? _friend;
    private string _token = string.Empty;

    private string TripUrl => $"/api/trips/{existing.Trip.Id}";

    private HttpClient Friend
    {
        get
        {
            if (_friend is null)
            {
                _friend = factory.CreateClient();
                _friend.DefaultRequestHeaders.Add(TestAuthHandler.Header, _friendId.ToString());
                _friend.DefaultRequestHeaders.Add(TestClientAddressStartupFilter.Header, TestClientAddressStartupFilter.NewAddress());
            }

            return _friend;
        }
    }

    public void Dispose() => _friend?.Dispose();

    [Given("I created a {string} invite link")]
    public async Task GivenICreatedAnInviteLink(string role)
    {
        var created = await client.PostAsJsonAsync($"{TripUrl}/invite", new MemberRoleDto { Role = Enum.Parse<TripRole>(role) }, ApiJson.Options);
        created.EnsureSuccessStatusCode();
        _token = (await created.Content.ReadFromJsonAsync<InviteDto>(ApiJson.Options))!.Token;
    }

    [Given("I turned the invite link off")]
    public async Task GivenITurnedTheInviteLinkOff()
    {
        (await client.DeleteAsync($"{TripUrl}/invite")).EnsureSuccessStatusCode();
    }

    [When("my friend opens the invite link")]
    public async Task WhenMyFriendOpensTheInviteLink()
    {
        response.Message = await Friend.GetAsync($"/api/invites/{_token}");
    }

    [Then("the invite is for {string} as {string}")]
    public async Task ThenTheInviteIsFor(string name, string role)
    {
        var preview = await response.Message.Content.ReadFromJsonAsync<InvitePreviewDto>(ApiJson.Options);

        Assert.That(preview!.TripName, Is.EqualTo(name));
        Assert.That(preview.Role, Is.EqualTo(Enum.Parse<TripRole>(role)));
    }

    [Given("my friend accepted the invite")]
    public async Task GivenMyFriendAcceptedTheInvite()
    {
        await WhenMyFriendAcceptsTheInvite();
        response.Message.EnsureSuccessStatusCode();
    }

    [When("my friend accepts the invite")]
    public async Task WhenMyFriendAcceptsTheInvite()
    {
        response.Message = await Friend.PostAsync($"/api/invites/{_token}/accept", null);
    }

    [Then("my friend is a {string} of the trip")]
    public async Task ThenMyFriendIsAOfTheTrip(string role)
    {
        var access = await Friend.GetFromJsonAsync<TripAccessDto>($"{TripUrl}/access", ApiJson.Options);
        Assert.That(access!.Role, Is.EqualTo(Enum.Parse<TripRole>(role)));
    }

    [Then("my friend sees the trip as {string} in their list")]
    public async Task ThenMyFriendSeesTheTripAs(string role)
    {
        var trips = await Friend.GetFromJsonAsync<List<TripDto>>("/api/trips", ApiJson.Options);
        Assert.That(trips!.Single(trip => trip.Id == existing.Trip.Id).Role, Is.EqualTo(Enum.Parse<TripRole>(role)));
    }

    [Then("I see the trip as {string} in my list")]
    public async Task ThenISeeTheTripAs(string role)
    {
        var trips = await client.GetFromJsonAsync<List<TripDto>>("/api/trips", ApiJson.Options);
        Assert.That(trips!.Single(trip => trip.Id == existing.Trip.Id).Role, Is.EqualTo(Enum.Parse<TripRole>(role)));
    }

    [Then("my friend can see the schedule")]
    public async Task ThenMyFriendCanSeeTheSchedule()
    {
        Assert.That((await Friend.GetAsync($"{TripUrl}/schedule")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Then("my friend cannot see the trip")]
    public async Task ThenMyFriendCannotSeeTheTrip()
    {
        Assert.That((await Friend.GetAsync(TripUrl)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [When("my friend adds an activity {string} on {DateOnly} from {TimeOnly} to {TimeOnly}")]
    public async Task WhenMyFriendAddsAnActivity(string name, DateOnly date, TimeOnly start, TimeOnly end)
    {
        response.Message = await Friend.PostAsJsonAsync($"{TripUrl}/activities", new SaveActivityDto
        {
            Name = name,
            Date = date,
            StartTime = start,
            EndTime = end,
        }, ApiJson.Options);
    }

    [When("I make my friend an {string}")]
    public async Task WhenIMakeMyFriendAn(string role)
    {
        response.Message = await client.PutAsJsonAsync($"{TripUrl}/members/{_friendId}", new MemberRoleDto { Role = Enum.Parse<TripRole>(role) }, ApiJson.Options);
    }

    [Then("the members are {string}")]
    public async Task ThenTheMembersAre(string expected)
    {
        var members = await client.GetFromJsonAsync<List<TripMemberDto>>($"{TripUrl}/members", ApiJson.Options);
        var described = members!.Select(member => member.IsYou ? $"{member.Role} (you)" : member.Role.ToString());

        Assert.That(string.Join(", ", described), Is.EqualTo(expected));
    }

    [When("I remove my friend from the trip")]
    public async Task WhenIRemoveMyFriendFromTheTrip()
    {
        response.Message = await client.DeleteAsync($"{TripUrl}/members/{_friendId}");
    }

    [When("my friend creates a {string} invite link")]
    public async Task WhenMyFriendCreatesAnInviteLink(string role)
    {
        response.Message = await Friend.PostAsJsonAsync($"{TripUrl}/invite", new MemberRoleDto { Role = Enum.Parse<TripRole>(role) }, ApiJson.Options);
    }

    [When("my friend leaves the trip")]
    public async Task WhenMyFriendLeavesTheTrip()
    {
        response.Message = await Friend.DeleteAsync($"{TripUrl}/members/{_friendId}");
    }

    [When("my friend deletes the trip")]
    public async Task WhenMyFriendDeletesTheTrip()
    {
        response.Message = await Friend.DeleteAsync(TripUrl);
    }
}
