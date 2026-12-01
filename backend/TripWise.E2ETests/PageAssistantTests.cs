using Microsoft.Playwright;

namespace TripWise.E2ETests;

[Parallelizable(ParallelScope.Self)]
public class PageAssistantTests : SchedulePageTest
{
    private const string OverviewAnswer =
        "This page shows where the money goes. The tiles sum up the trip, the spend by day chart stacks activities (blue) and the stay (orange) for each day, and the other cards break the spend down by category, by currency and by the biggest expenses.";

    [SetUp]
    public async Task RequireFakePlanner()
    {
        await RequireFakePlacesAsync();

        var response = await Page.APIRequest.PostAsync($"/api/trips/{TripId}/planner/messages", new()
        {
            DataObject = new { message = "What does this page mean?", page = "Overview", history = Array.Empty<object>(), changes = Array.Empty<object>() },
        });
        var reply = (await response.JsonAsync())!.Value.GetProperty("message").GetString();

        if (reply != OverviewAnswer)
        {
            Assert.Ignore("These tests need the fake planner model.");
        }
    }

    private ILocator Planner() => Page.GetByTestId("planner-panel");

    private async Task AskAsync(string message)
    {
        var input = Planner().Locator("textarea[name='plannerMessage']");
        await input.FillAsync(message);
        await input.PressAsync("Enter");
    }

    [Test]
    public async Task OnTheOverview_TheAssistantExplainsTheChart()
    {
        await Page.GetByTestId("nav-overview").ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Overview", Level = 1 })).ToBeVisibleAsync();

        await Page.GetByTestId("plan-with-ai").ClickAsync();
        await AskAsync("What does this chart mean?");

        await Expect(Planner().GetByTestId("planner-message").Last).ToHaveTextAsync(OverviewAnswer);
        await Expect(Planner().GetByTestId("planner-proposal")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task OnTheChecklist_AChineseQuestionGetsAChineseAnswer()
    {
        await Page.GetByTestId("nav-checklist").ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Checklist", Level = 1 })).ToBeVisibleAsync();

        await Page.GetByTestId("plan-with-ai").ClickAsync();
        await AskAsync("這頁是什麼意思？");

        await Expect(Planner().GetByTestId("planner-message").Last).ToContainTextAsync("這頁是待辦清單");
    }

    [Test]
    public async Task TheChatFollowsTheTripAcrossPagesAndApplyingRefreshesThePage()
    {
        await Page.GetByTestId("plan-with-ai").ClickAsync();
        await AskAsync("Add Senso-ji on day 1");
        await Expect(Planner().GetByTestId("planner-change")).ToHaveCountAsync(1);

        await Page.GetByTestId("nav-overview").ClickAsync();
        await Expect(Page.GetByTestId("activity-total")).ToContainTextAsync("0");
        await Expect(Planner().GetByTestId("planner-change")).ToHaveCountAsync(1);

        await Planner().GetByTestId("planner-apply").ClickAsync();

        await Expect(Planner().GetByTestId("planner-message").Last).ToHaveTextAsync("Applied 1 change to your trip.");
        await Expect(Page.GetByTestId("activity-total")).ToContainTextAsync("1");
    }

    [Test]
    public async Task EveryPageHasTheAssistant()
    {
        await Expect(Page.GetByTestId("plan-with-ai")).ToBeVisibleAsync();

        foreach (var nav in new[] { "nav-overview", "nav-checklist" })
        {
            await Page.GetByTestId(nav).ClickAsync();
            await Expect(Page.GetByTestId("plan-with-ai")).ToBeVisibleAsync();
        }

        await Page.GotoAsync("/trips");
        await Expect(Page.GetByTestId("plan-with-ai")).ToBeVisibleAsync();
        await Page.GotoAsync("/");
        await Expect(Page.GetByTestId("plan-with-ai")).ToBeVisibleAsync();
    }
}
