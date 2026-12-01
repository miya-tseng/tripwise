using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TripWise.Application.Planning;
using TripWise.Infrastructure.Gemini;
using TripWise.Infrastructure.Planning;
using TripWise.Infrastructure.Suggestions;
using TripWise.IntegrationTests.Support;

namespace TripWise.IntegrationTests.Planning;

public class GeminiPlannerModelTests
{
    private static readonly PlannerSnapshot Snapshot = new("Tokyo", "Tokyo", new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 2), [], []);

    private StubHttpHandler _handler = null!;
    private GeminiPlannerModel _model = null!;

    private static string Body(params object[] parts) => JsonSerializer.Serialize(new
    {
        candidates = new[] { new { content = new { role = "model", parts } } },
    });

    private static PlannerPrompt Prompt(params PlannerMessage[] messages) =>
        new("Plan well.", messages, PlannerTools.Definitions, Snapshot);

    private static Dictionary<string, JsonElement> Arguments(object value) =>
        JsonSerializer.SerializeToElement(value).EnumerateObject().ToDictionary(property => property.Name, property => property.Value);

    [SetUp]
    public void SetUp()
    {
        _handler = new StubHttpHandler();
        var options = new GeminiOptions
        {
            ApiKey = "gemini-key",
            Model = "primary-model",
            FallbackModels = ["fallback-model"],
            PlannerModel = "planner-model",
            RetryDelay = TimeSpan.Zero,
        };
        var httpClient = new HttpClient(_handler) { BaseAddress = options.BaseUrl };
        _model = new GeminiPlannerModel(
            new GeminiClient(httpClient, Options.Create(options), NullLogger<GeminiClient>.Instance),
            Options.Create(options));
    }

    [TearDown]
    public void TearDown() => _handler.Dispose();

    [Test]
    public async Task NextAsync_SendsTheInstructionsTheConversationAndTheTools()
    {
        _handler.RespondAlways(HttpStatusCode.OK, Body(new { text = "Hi" }));

        await _model.NextAsync(Prompt(new UserMessage("Plan lunch"), new ModelMessage("Sure"), new UserMessage("Thanks")));

        var request = _handler.Requests.Single();
        var body = JsonDocument.Parse(request.Body!).RootElement;
        var contents = body.GetProperty("contents");
        var declarations = body.GetProperty("tools")[0].GetProperty("functionDeclarations");
        var add = declarations.EnumerateArray().Single(item => item.GetProperty("name").GetString() == "add_activity");
        var parameters = add.GetProperty("parameters");

        Assert.Multiple(() =>
        {
            Assert.That(request.Uri, Does.EndWith("models/planner-model:generateContent"));
            Assert.That(body.GetProperty("generationConfig").GetProperty("maxOutputTokens").GetInt32(), Is.EqualTo(4096));
            Assert.That(body.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString(), Is.EqualTo("Plan well."));
            Assert.That(contents.EnumerateArray().Select(item => item.GetProperty("role").GetString()), Is.EqualTo(new[] { "user", "model", "user" }));
            Assert.That(contents[1].GetProperty("parts")[0].GetProperty("text").GetString(), Is.EqualTo("Sure"));
            Assert.That(declarations.GetArrayLength(), Is.EqualTo(3));
            Assert.That(parameters.GetProperty("type").GetString(), Is.EqualTo("OBJECT"));
            Assert.That(parameters.GetProperty("properties").GetProperty("cost").GetProperty("type").GetString(), Is.EqualTo("NUMBER"));
            Assert.That(parameters.GetProperty("properties").GetProperty("category").GetProperty("enum").GetArrayLength(), Is.EqualTo(6));
            Assert.That(parameters.GetProperty("properties").GetProperty("place").TryGetProperty("enum", out _), Is.False);
            Assert.That(parameters.GetProperty("required").EnumerateArray().Select(item => item.GetString()), Is.EqualTo(new[] { "date", "start_time", "end_time", "category" }));
        });
    }

    [Test]
    public async Task NextAsync_ReadsFunctionCallsWithTheirThoughtSignatures()
    {
        _handler.RespondAlways(HttpStatusCode.OK, Body(
            new { text = "thinking", thought = true },
            new { functionCall = new { name = "add_activity", args = new { place = "Senso-ji", date = "2026-12-01" } }, thoughtSignature = "sig-1" },
            new { functionCall = new { name = "remove_activity", args = new { @ref = "new-1" } } }));

        var turn = await _model.NextAsync(Prompt(new UserMessage("Temple")));

        Assert.Multiple(() =>
        {
            Assert.That(turn.Text, Is.Empty);
            Assert.That(turn.ToolCalls.Select(call => call.Name), Is.EqualTo(new[] { "add_activity", "remove_activity" }));
            Assert.That(turn.ToolCalls[0].Arguments["place"].GetString(), Is.EqualTo("Senso-ji"));
            Assert.That(turn.ToolCalls[0].Signature, Is.EqualTo("sig-1"));
            Assert.That(turn.ToolCalls[1].Signature, Is.Null);
            Assert.That(turn.ToolCalls.Select(call => call.Id).Distinct().Count(), Is.EqualTo(2));
        });
    }

    [Test]
    public async Task NextAsync_ReadsTheFinalTextWithoutThoughts()
    {
        _handler.RespondAlways(HttpStatusCode.OK, Body(new { text = "hidden", thought = true }, new { text = "Here is your plan." }));

        var turn = await _model.NextAsync(Prompt(new UserMessage("Plan")));

        Assert.That(turn.Text, Is.EqualTo("Here is your plan."));
        Assert.That(turn.ToolCalls, Is.Empty);
    }

    [Test]
    public async Task NextAsync_SendsToolCallsBackWithSignaturesAndTheirResults()
    {
        _handler.RespondAlways(HttpStatusCode.OK, Body(new { text = "Done" }));
        var call = new PlannerToolCall("call-1", "add_activity", Arguments(new { place = "Senso-ji" }), "sig-1");

        await _model.NextAsync(Prompt(
            new UserMessage("Temple"),
            new ModelToolCalls([call]),
            new ToolResults([new PlannerToolResult("call-1", "add_activity", false, "It overlaps.")])));

        var contents = JsonDocument.Parse(_handler.Requests.Single().Body!).RootElement.GetProperty("contents");
        var callPart = contents[1].GetProperty("parts")[0];
        var resultPart = contents[2].GetProperty("parts")[0].GetProperty("functionResponse");

        Assert.Multiple(() =>
        {
            Assert.That(contents[1].GetProperty("role").GetString(), Is.EqualTo("model"));
            Assert.That(callPart.GetProperty("thoughtSignature").GetString(), Is.EqualTo("sig-1"));
            Assert.That(callPart.GetProperty("functionCall").GetProperty("name").GetString(), Is.EqualTo("add_activity"));
            Assert.That(callPart.GetProperty("functionCall").GetProperty("args").GetProperty("place").GetString(), Is.EqualTo("Senso-ji"));
            Assert.That(contents[2].GetProperty("role").GetString(), Is.EqualTo("user"));
            Assert.That(resultPart.GetProperty("name").GetString(), Is.EqualTo("add_activity"));
            Assert.That(resultPart.GetProperty("response").GetProperty("ok").GetBoolean(), Is.False);
            Assert.That(resultPart.GetProperty("response").GetProperty("result").GetString(), Is.EqualTo("It overlaps."));
        });
    }

    [Test]
    public async Task NextAsync_FallsBackToTheNextModel()
    {
        _handler.RespondOnce(HttpStatusCode.InternalServerError, "{}");
        _handler.RespondOnce(HttpStatusCode.OK, Body(new { text = "Hi" }));

        var turn = await _model.NextAsync(Prompt(new UserMessage("Hi")));

        Assert.That(turn.Text, Is.EqualTo("Hi"));
        Assert.That(_handler.Requests[1].Uri, Does.EndWith("models/fallback-model:generateContent"));
    }

    [Test]
    public void NextAsync_WhenEveryModelFails_ThrowsUnavailable()
    {
        _handler.RespondAlways(HttpStatusCode.InternalServerError, "{}");

        Assert.ThrowsAsync<PlannerUnavailableException>(() => _model.NextAsync(Prompt(new UserMessage("Hi"))));
    }
}
