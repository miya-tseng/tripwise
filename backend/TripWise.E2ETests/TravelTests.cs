using Microsoft.Playwright;

namespace TripWise.E2ETests;

[Parallelizable(ParallelScope.Self)]
public class TravelTests : SchedulePageTest
{
    [SetUp]
    public Task RequireFakePlaces() => RequireFakePlacesAsync();

    private ILocator Leg() => Page.GetByTestId("schedule-day").First.GetByTestId("travel-leg");

    [Test]
    public async Task ConsecutivePlaces_ShowTheTravelTimeAndDistance()
    {
        await AddPlaceAsync("senso", "Senso-ji", day: 1, "09:00", "10:00");
        await AddPlaceAsync("skytree", "Tokyo Skytree", day: 1, "10:30", "12:00");

        await Expect(Leg().GetByTestId("travel-summary")).ToHaveTextAsync("12 min · 1.8 km");
        await Expect(Leg().Locator("input[name='travel-mode']")).ToHaveValueAsync("Transit");
        await Expect(Leg().GetByTestId("travel-warning")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task ChoosingToWalk_UpdatesTheTimeAndIsKept()
    {
        await AddPlaceAsync("senso", "Senso-ji", day: 1, "09:00", "10:00");
        await AddPlaceAsync("skytree", "Tokyo Skytree", day: 1, "10:30", "12:00");
        await Expect(Leg().GetByTestId("travel-summary")).ToHaveTextAsync("12 min · 1.8 km");

        await Leg().GetByTestId("travel-mode").GetByTestId("select-trigger").ClickAsync();
        await Leg().GetByTestId("select-option").Filter(new() { HasText = "Walk" }).ClickAsync();

        await Expect(Leg().GetByTestId("travel-summary")).ToHaveTextAsync("23 min · 1.8 km");
        await Page.ReloadAsync();
        await Expect(Leg().Locator("input[name='travel-mode']")).ToHaveValueAsync("Walk");
    }

    [Test]
    public async Task TooLittleTimeBetweenPlaces_IsHighlighted()
    {
        await AddPlaceAsync("senso", "Senso-ji", day: 1, "09:00", "10:00");
        await AddPlaceAsync("skytree", "Tokyo Skytree", day: 1, "10:05", "12:00");

        await Expect(Leg().GetByTestId("travel-warning")).ToContainTextAsync("Not enough time to get there");
    }
}
