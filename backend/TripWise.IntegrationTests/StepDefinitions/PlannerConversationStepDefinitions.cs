using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using TripWise.Application.Dtos;
using TripWise.Infrastructure.Data;
using TripWise.Infrastructure.Data.Planning;
using TripWise.IntegrationTests.Support;

namespace TripWise.IntegrationTests.StepDefinitions;

[Binding]
public class PlannerConversationStepDefinitions(
    HttpClient client,
    ApiResponse response,
    ScenarioTrip existing,
    TripWiseApiFactory factory)
{
    private const string NewTripUrl = "/api/planner/conversation";

    private string TripUrl => $"/api/trips/{existing.Trip.Id}/planner/conversation";

    private static List<PlannerMessageDto> Parse(string chat) =>
        chat.Length == 0
            ? []
            : chat.Split(" | ")
                .Select(line => line.Split(": ", 2))
                .Select(parts => new PlannerMessageDto { Role = Enum.Parse<PlannerRole>(parts[0]), Text = parts[1] })
                .ToList();

    private static string Format(IEnumerable<PlannerMessageDto> messages) =>
        string.Join(" | ", messages.Select(message => $"{message.Role}: {message.Text}"));

    private async Task SaveAsync(string url, List<PlannerMessageDto> messages)
    {
        response.Message = await client.PutAsJsonAsync(url, new PlannerConversationDto { Messages = messages }, ApiJson.Options);
    }

    private async Task<List<PlannerMessageDto>> LoadAsync(string url)
    {
        var conversation = await client.GetFromJsonAsync<PlannerConversationDto>(url, ApiJson.Options);
        return conversation!.Messages;
    }

    [Given("I saved the trip chat {string}")]
    public async Task GivenISavedTheTripChat(string chat)
    {
        await SaveAsync(TripUrl, Parse(chat));
        response.Message.EnsureSuccessStatusCode();
    }

    [When("I save the trip chat {string}")]
    public Task WhenISaveTheTripChat(string chat) => SaveAsync(TripUrl, Parse(chat));

    [When("I save the new trip chat {string}")]
    public Task WhenISaveTheNewTripChat(string chat) => SaveAsync(NewTripUrl, Parse(chat));

    [When("I save a trip chat with {int} messages")]
    public Task WhenISaveATripChatWithMessages(int count) =>
        SaveAsync(TripUrl, Enumerable.Range(1, count)
            .Select(number => new PlannerMessageDto { Role = PlannerRole.User, Text = $"message {number}" })
            .ToList());

    [When("I save a trip chat with a message of {int} characters")]
    public Task WhenISaveATripChatWithAMessageOfCharacters(int length) =>
        SaveAsync(TripUrl, [new PlannerMessageDto { Role = PlannerRole.User, Text = new string('a', length) }]);

    [When("I get the trip chat")]
    public async Task WhenIGetTheTripChat()
    {
        response.Message = await client.GetAsync(TripUrl);
    }

    [When("I get the chat of an unknown trip")]
    public async Task WhenIGetTheChatOfAnUnknownTrip()
    {
        response.Message = await client.GetAsync($"/api/trips/{Guid.NewGuid()}/planner/conversation");
    }

    [Then("the trip chat is {string}")]
    public async Task ThenTheTripChatIs(string chat)
    {
        Assert.That(Format(await LoadAsync(TripUrl)), Is.EqualTo(chat));
    }

    [Then("the new trip chat is {string}")]
    public async Task ThenTheNewTripChatIs(string chat)
    {
        Assert.That(Format(await LoadAsync(NewTripUrl)), Is.EqualTo(chat));
    }

    [Then("the trip chat has {int} messages ending with {string}")]
    public async Task ThenTheTripChatHasMessagesEndingWith(int count, string last)
    {
        var messages = await LoadAsync(TripUrl);

        Assert.That(messages, Has.Count.EqualTo(count));
        Assert.That(messages[^1].Text, Is.EqualTo(last));
    }

    [Then("no chat is stored for the deleted trip")]
    public async Task ThenNoChatIsStoredForTheDeletedTrip()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.That(
            await dbContext.Set<PlannerConversationRecord>().AnyAsync(item => item.TripId == existing.Trip.Id),
            Is.False);
    }
}
