using Microsoft.Playwright;

namespace TripWise.E2ETests;

[Parallelizable(ParallelScope.Self)]
public class PlannerTests : SchedulePageTest
{
    private const string FakeHelpReply = "Tell me which places you would like to visit, for example \"Add Senso-ji on day 1\" or \"Plan my trip\".";

    [SetUp]
    public async Task RequireFakePlanner()
    {
        await RequireFakePlacesAsync();

        var response = await Page.APIRequest.PostAsync($"/api/trips/{TripId}/planner/messages", new()
        {
            DataObject = new { message = "Hello", history = Array.Empty<object>(), changes = Array.Empty<object>() },
        });
        var reply = (await response.JsonAsync())!.Value.GetProperty("message").GetString();

        if (reply != FakeHelpReply)
        {
            Assert.Ignore("These tests need the fake planner model.");
        }
    }

    private ILocator Planner() => Page.GetByTestId("planner-panel");

    private ILocator Changes() => Planner().GetByTestId("planner-change");

    private async Task AskAsync(string message)
    {
        await Planner().Locator("textarea[name='plannerMessage']").FillAsync(message);
        await Planner().Locator("textarea[name='plannerMessage']").PressAsync("Enter");
    }

    [Test]
    public async Task ThePlannerButtonFloatsInTheBottomRightCorner()
    {
        var button = Page.GetByTestId("plan-with-ai");

        await Expect(button).ToHaveTextAsync("✨Plan with AI");
        await Expect(button).ToBeInViewportAsync();
        var box = (await button.BoundingBoxAsync())!;
        var viewport = Page.ViewportSize!;
        Assert.That(box.X + box.Width, Is.GreaterThan(viewport.Width - 60));
        Assert.That(box.Y + box.Height, Is.GreaterThan(viewport.Height - 60));
        await Expect(Page.GetByTestId("trip-bar").GetByTestId("plan-with-ai")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task ThePlannerOpensAsAChatWindowAboveTheButtonAndKeepsThePageUsable()
    {
        await AddActivityAsync("Breakfast", day: 1, "08:00", "09:00");
        var button = Page.GetByTestId("plan-with-ai");

        await button.ClickAsync();

        await Expect(Planner()).ToBeVisibleAsync();
        await Expect(Page.Locator(".backdrop")).ToHaveCountAsync(0);
        await Expect(button).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(button).ToHaveTextAsync("✕Close");
        await Page.WaitForFunctionAsync(
            "() => getComputedStyle(document.querySelector('[data-testid=planner-panel]')).transform === 'none'");
        var panel = (await Planner().BoundingBoxAsync())!;
        var buttonBox = (await button.BoundingBoxAsync())!;
        Assert.That(panel.Y + panel.Height, Is.LessThanOrEqualTo(buttonBox.Y));
        Assert.That(panel.X + panel.Width, Is.EqualTo(buttonBox.X + buttonBox.Width).Within(1));

        await ActivityItem("Breakfast").GetByTestId("activity-name").ClickAsync();
        await Expect(Dialog()).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Escape");

        await button.ClickAsync();
        await Expect(Planner()).ToHaveCountAsync(0);
        await Expect(button).ToHaveTextAsync("✨Plan with AI");
    }

    [Test]
    public async Task Asking_ShowsAProposalWithoutChangingTheTrip()
    {
        await AddActivityAsync("Breakfast", day: 1, "08:00", "09:00");

        await Page.GetByTestId("plan-with-ai").ClickAsync();
        await Expect(Planner().GetByTestId("planner-intro")).ToBeVisibleAsync();
        await AskAsync("Add Senso-ji and Tokyo Skytree on day 1");

        await Expect(Planner().GetByTestId("planner-message")).ToHaveTextAsync(
            ["Add Senso-ji and Tokyo Skytree on day 1", "I proposed 2 changes. Review them and press Apply."]);
        await Expect(Changes()).ToHaveCountAsync(2);
        await Expect(Changes().Nth(0)).ToContainTextAsync("Senso-ji");
        await Expect(Changes().Nth(0)).ToContainTextAsync("Day 1 · 09:30–11:00");
        await Expect(Changes().Nth(0)).ToContainTextAsync("Asakusa");
        await Expect(Changes().Nth(1)).ToContainTextAsync("Tokyo Skytree");
        await Expect(ActivityNames(1)).ToHaveTextAsync(["Breakfast"]);
    }

    [Test]
    public async Task Apply_AddsTheProposedActivitiesToTheItinerary()
    {
        await AddActivityAsync("Breakfast", day: 1, "08:00", "09:00");
        await Page.GetByTestId("plan-with-ai").ClickAsync();
        await AskAsync("Add Senso-ji and Tokyo Skytree on day 1");
        await Expect(Changes()).ToHaveCountAsync(2);

        await Planner().GetByTestId("planner-apply").ClickAsync();

        await Expect(Planner().GetByTestId("planner-message").Last).ToHaveTextAsync("Applied 2 changes to your trip.");
        await Expect(Planner().GetByTestId("planner-proposal")).ToHaveCountAsync(0);
        await Planner().GetByTestId("close-planner").ClickAsync();
        await Expect(ActivityNames(1)).ToHaveTextAsync(["Breakfast", "Senso-ji", "Tokyo Skytree"]);
        await Expect(ActivityItem("Senso-ji").GetByTestId("activity-address")).ToContainTextAsync("Asakusa");
    }

    [Test]
    public async Task FollowUp_ChangesTheProposalAndDiscardDropsIt()
    {
        await AddActivityAsync("Breakfast", day: 1, "08:00", "09:00");
        await Page.GetByTestId("plan-with-ai").ClickAsync();
        await AskAsync("Add Senso-ji on day 1");
        await Expect(Changes()).ToHaveCountAsync(1);

        await AskAsync("Move Breakfast to day 2 at 08:30");

        await Expect(Changes()).ToHaveCountAsync(2);
        await Expect(Changes().Nth(1)).ToContainTextAsync("Breakfast");
        await Expect(Changes().Nth(1)).ToContainTextAsync("Day 1 · 08:00 → Day 2 · 08:30–09:30");

        await Planner().GetByTestId("planner-discard").ClickAsync();

        await Expect(Changes()).ToHaveCountAsync(0);
        await Planner().GetByTestId("close-planner").ClickAsync();
        await Expect(ActivityNames(1)).ToHaveTextAsync(["Breakfast"]);
    }

    [Test]
    public async Task ARuleBreakingRequest_IsExplainedAndNothingIsProposed()
    {
        await AddActivityAsync("Breakfast", day: 1, "08:00", "09:00");
        await Page.GetByTestId("plan-with-ai").ClickAsync();

        await AskAsync("Move Breakfast to day 9");

        await Expect(Planner().GetByTestId("planner-message").Last)
            .ToHaveTextAsync("I could not change the plan: Activity date must be within the trip dates.");
        await Expect(Changes()).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Escape_ClosesThePlannerAndTheChatIsKept()
    {
        await Page.GetByTestId("plan-with-ai").ClickAsync();
        await AskAsync("Add Senso-ji on day 2");
        await Expect(Changes()).ToHaveCountAsync(1);

        await Page.Keyboard.PressAsync("Escape");
        await Expect(Planner()).ToHaveCountAsync(0);
        await Page.GetByTestId("plan-with-ai").ClickAsync();

        await Expect(Changes()).ToHaveCountAsync(1);
        await Planner().GetByTestId("planner-start-over").ClickAsync();
        await Expect(Planner().GetByTestId("planner-intro")).ToBeVisibleAsync();
    }
}

[Parallelizable(ParallelScope.Self)]
public class PlannerPhoneTests : SchedulePageTest
{
    public override BrowserNewContextOptions ContextOptions()
    {
        var options = base.ContextOptions();
        options.ViewportSize = new() { Width = 390, Height = 844 };
        options.IsMobile = true;
        options.HasTouch = true;
        return options;
    }

    [Test]
    public async Task ThePlannerButtonSitsAboveTheAddButton()
    {
        var planner = Page.GetByTestId("plan-with-ai");
        var add = Page.GetByTestId("fab");
        await Expect(planner).ToBeInViewportAsync();
        var plannerBox = (await planner.BoundingBoxAsync())!;
        var addBox = (await add.BoundingBoxAsync())!;
        Assert.That(plannerBox.Y + plannerBox.Height, Is.LessThanOrEqualTo(addBox.Y));
        Assert.That(plannerBox.X + plannerBox.Width, Is.EqualTo(addBox.X + addBox.Width).Within(1));

        await planner.TapAsync();

        var panel = Page.GetByTestId("planner-panel");
        await Expect(panel).ToBeVisibleAsync();
        await Expect(panel.Locator("textarea[name='plannerMessage']")).ToBeInViewportAsync();

        await panel.Locator("textarea[name='plannerMessage']").FillAsync("Hello");
        await panel.GetByTestId("planner-send").TapAsync();
        await Expect(panel.GetByTestId("planner-message")).ToHaveCountAsync(2);

        await panel.GetByTestId("close-planner").TapAsync();
        await Expect(panel).ToHaveCountAsync(0);
    }

    [Test]
    public async Task TheAddMenuCoversThePlannerButtonAndStaysUsable()
    {
        await Page.GetByTestId("fab").TapAsync();

        await Page.GetByTestId("fab-add-activity").TapAsync();

        await Expect(Page.GetByTestId("activity-dialog")).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("fab-plan-with-ai")).ToHaveCountAsync(0);
    }
}
