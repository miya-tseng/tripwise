using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;

namespace TripWise.E2ETests;

[Parallelizable(ParallelScope.Self)]
public class NewTripPlannerTests : PageTest
{
    private static readonly string BaseUrl =
        Environment.GetEnvironmentVariable("E2E_BASE_URL") ?? "http://localhost:5173";

    private string? _createdTripId;

    public override BrowserNewContextOptions ContextOptions() => new() { BaseURL = BaseUrl };

    [SetUp]
    public async Task OpenHomePage()
    {
        await TestBrowser.PrepareAsync(Context);

        var response = await Page.APIRequest.PostAsync("/api/planner/messages", new()
        {
            DataObject = new { message = "想出去玩", history = Array.Empty<object>(), changes = Array.Empty<object>() },
        });
        var reply = (await response.JsonAsync())!.Value.GetProperty("message").GetString();

        if (reply?.StartsWith("想去哪裡玩呢", StringComparison.Ordinal) != true)
        {
            Assert.Ignore("These tests need the fake planner model.");
        }

        await TestBrowser.ClearNewTripChatAsync(Page.APIRequest);
        await Page.GotoAsync("/");
        await Expect(Page.GetByTestId("app-bar")).ToBeVisibleAsync();
    }

    [TearDown]
    public async Task DeleteCreatedTripAndChat()
    {
        if (_createdTripId is not null)
        {
            await Page.APIRequest.DeleteAsync($"/api/trips/{_createdTripId}");
        }

        await TestBrowser.ClearNewTripChatAsync(Page.APIRequest);
    }

    private ILocator Planner() => Page.GetByTestId("planner-panel");

    private async Task AskAsync(string message)
    {
        var input = Planner().Locator("textarea[name='plannerMessage']");
        await input.FillAsync(message);
        await input.PressAsync("Enter");
    }

    [Test]
    public async Task OneSentence_ProposesAndCreatesTheTripWithItsItinerary()
    {
        await Page.GetByTestId("plan-with-ai").ClickAsync();
        await Expect(Planner().GetByTestId("planner-intro")).ToContainTextAsync("Create trip");

        await AskAsync("2031-03-10 去京都玩 2 天，幫我排行程");

        await Expect(Planner().GetByTestId("planner-message").Last).ToHaveTextAsync("我提議了 2 項變更，確認後按下方按鈕套用。");
        await Expect(Planner().GetByTestId("planner-trip")).ToContainTextAsync("Kyoto");
        await Expect(Planner().GetByTestId("planner-trip")).ToContainTextAsync("2 days");
        await Expect(Planner().GetByTestId("planner-apply")).ToHaveTextAsync("Create trip");
        await Expect(Planner().GetByTestId("planner-change")).ToHaveCountAsync(2);
        await Expect(Planner().GetByTestId("planner-change").First).ToContainTextAsync("Fushimi Inari Taisha");

        await Planner().GetByTestId("planner-apply").ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/trips/[0-9a-f-]+"));
        _createdTripId = Page.Url.Split("/trips/")[1].Split(['?', '/'])[0];
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Kyoto" })).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("schedule-day").First.GetByTestId("activity-name"))
            .ToHaveTextAsync(["Fushimi Inari Taisha", "Kiyomizu-dera"]);
        await Expect(Planner().GetByTestId("planner-message").First).ToHaveTextAsync("2031-03-10 去京都玩 2 天，幫我排行程");
        await Expect(Planner().GetByTestId("planner-message").Last).ToHaveTextAsync("Created \"Kyoto\". Ask me to change anything in it.");
    }

    [Test]
    public async Task AnEnglishQuestion_GetsAnEnglishAnswer()
    {
        await Page.GetByTestId("plan-with-ai").ClickAsync();

        await AskAsync("I want to travel somewhere");

        await Expect(Planner().GetByTestId("planner-message").Last).ToContainTextAsync("Where would you like to go?");
    }

    [Test]
    public async Task WithoutADestination_ThePlannerAsksWhere()
    {
        await Page.GetByTestId("plan-with-ai").ClickAsync();

        await AskAsync("想出去玩");

        await Expect(Planner().GetByTestId("planner-message").Last).ToContainTextAsync("想去哪裡玩呢");
        await Expect(Planner().GetByTestId("planner-proposal")).ToHaveCountAsync(0);
    }
}
