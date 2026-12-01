using Microsoft.Playwright;

namespace TripWise.E2ETests;

[Parallelizable(ParallelScope.Self)]
public class BestRouteTests : SchedulePageTest
{
    [SetUp]
    public async Task AddAZigzagDay()
    {
        await RequireFakePlacesAsync();
        await AddPlaceAsync("senso", "Senso-ji", day: 1, "09:00", "10:00");
        await AddPlaceAsync("tokyo tower", "Tokyo Tower", day: 1, "10:30", "11:30");
        await AddPlaceAsync("skytree", "Tokyo Skytree", day: 1, "12:30", "13:30");
    }

    private ILocator RouteDialog() => Page.GetByTestId("best-route-dialog");

    [Test]
    public async Task BestRoute_PreviewsAShorterOrderAndChangesNothingUntilApplied()
    {
        await ScheduleDay(1).GetByTestId("best-route").ClickAsync();

        await Expect(RouteDialog().GetByTestId("best-route-saving")).ToContainTextAsync("Saves");
        await Expect(RouteDialog().GetByTestId("best-route-stop")).ToHaveCountAsync(3);
        await RouteDialog().GetByTestId("best-route-close").ClickAsync();

        await Expect(ActivityNames(1)).ToHaveTextAsync(["Senso-ji", "Tokyo Tower", "Tokyo Skytree"]);
    }

    [Test]
    public async Task BestRoute_AppliesTheNewOrderAndCanBeUndone()
    {
        await ScheduleDay(1).GetByTestId("best-route").ClickAsync();
        await RouteDialog().GetByTestId("best-route-apply").ClickAsync();

        await Expect(ActivityNames(1)).ToHaveTextAsync(["Tokyo Tower", "Senso-ji", "Tokyo Skytree"]);
        await Expect(Page.GetByTestId("best-route-notice-bar")).ToContainTextAsync("Day 1 was reordered.");

        await Page.GetByTestId("best-route-undo").ClickAsync();

        await Expect(ActivityNames(1)).ToHaveTextAsync(["Senso-ji", "Tokyo Tower", "Tokyo Skytree"]);
        await Expect(Page.GetByTestId("best-route-notice-bar")).ToContainTextAsync("Day 1 is back to how it was.");
    }
}
