using TripWise.Application.Planning;
using TripWise.Infrastructure.Planning;

namespace TripWise.IntegrationTests.Planning;

public class FakePlannerModelTests
{
    private static readonly DateOnly FirstDay = new(2026, 12, 1);

    private readonly FakePlannerModel _model = new(TimeProvider.System);

    private static PlannerPrompt Prompt(string text, string? destination = "Tokyo", params PlannedActivity[] activities) =>
        new("", [new UserMessage(text)], PlannerTools.Definitions,
            new PlannerSnapshot("Trip", destination, FirstDay, FirstDay.AddDays(1), activities, []));

    [Test]
    public async Task PlanningATrip_FillsEveryDayWithPlacesInTheDestination()
    {
        var turn = await _model.NextAsync(Prompt("Plan my trip please"));

        var places = turn.ToolCalls.Select(call => call.Arguments["place"].GetString()).ToList();
        var dates = turn.ToolCalls.Select(call => call.Arguments["date"].GetString()).ToList();
        Assert.That(places, Has.Count.EqualTo(4));
        Assert.That(dates, Is.EqualTo(new[] { "2026-12-01", "2026-12-01", "2026-12-02", "2026-12-02" }));
        Assert.That(turn.ToolCalls.Select(call => call.Arguments["start_time"].GetString()), Is.EqualTo(new[] { "09:00", "11:00", "09:00", "11:00" }));
    }

    [Test]
    public async Task PlanningATripWithoutADestination_UsesTheCityInTheTripName()
    {
        var turn = await _model.NextAsync(new PlannerPrompt("", [new UserMessage("Plan it")], PlannerTools.Definitions,
            new PlannerSnapshot("Kyoto weekend", null, FirstDay, FirstDay, [], [])));

        Assert.That(turn.ToolCalls.Select(call => call.Arguments["place"].GetString()), Is.EqualTo(new[] { "Fushimi Inari Taisha", "Kiyomizu-dera" }));
    }

    [Test]
    public async Task ChineseRequest_IsAnsweredInChinese()
    {
        var turn = await _model.NextAsync(Prompt("你好", destination: null));

        Assert.That(turn.Text, Is.EqualTo(FakePlannerModel.HelpReplyChinese));
    }

    [Test]
    public async Task UnclearRequest_AsksForPlaces()
    {
        var turn = await _model.NextAsync(Prompt("Hello", destination: null));

        Assert.That(turn.ToolCalls, Is.Empty);
        Assert.That(turn.Text, Is.EqualTo(FakePlannerModel.HelpReply));
    }

    [Test]
    public async Task AfterTheTools_SummarisesTheResults()
    {
        var prompt = new PlannerPrompt("", [new ToolResults(
        [
            new PlannerToolResult("call-1", "add_activity", true, "ok"),
            new PlannerToolResult("call-2", "add_activity", false, "It overlaps."),
        ])], PlannerTools.Definitions, new PlannerSnapshot("Trip", null, FirstDay, FirstDay, [], []));

        var turn = await _model.NextAsync(prompt);

        Assert.That(turn.Text, Is.EqualTo("I proposed 1 change. Review them and press Apply. Some did not fit: It overlaps."));
    }
}
