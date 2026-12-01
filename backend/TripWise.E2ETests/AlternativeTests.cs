using Microsoft.Playwright;

namespace TripWise.E2ETests;

[Parallelizable(ParallelScope.Self)]
public class AlternativeTests : SchedulePageTest
{
    [SetUp]
    public Task RequireFakePlaces() => RequireFakePlacesAsync();

    [Test]
    public async Task RainyDay_ShowsIndoorPlacesNearbyInTwoClicks()
    {
        await AddPlaceAsync("senso", "Senso-ji", day: 1, "10:00", "11:30");

        await ActivityItem("Senso-ji").GetByTestId("find-alternative").ClickAsync();
        await AlternativesDialog().GetByTestId("alternative-reason-raining").ClickAsync();

        await Expect(AlternativesDialog().GetByRole(AriaRole.Heading)).ToHaveTextAsync("Instead of Senso-ji");
        await Expect(AlternativesDialog().GetByTestId("alternative-name")).ToHaveTextAsync(
            ["Edo Shitamachi Traditional Crafts Museum", "EKIMISE Asakusa", "Cafe Otonova", "Sumida Aquarium"]);
        var museum = Alternative("Edo Shitamachi Traditional Crafts Museum");
        await Expect(museum.GetByTestId("alternative-distance")).ToHaveTextAsync("320 m");
        await Expect(museum.GetByTestId("alternative-rating")).ToHaveTextAsync("★ 4.2 (400)");
        await Expect(museum.GetByTestId("alternative-hours")).ToHaveTextAsync("Open at 10:00");
        await Expect(museum.GetByTestId("alternative-map-link"))
            .ToHaveAttributeAsync("href", new System.Text.RegularExpressions.Regex("query_place_id=fake-edo-crafts-museum$"));
    }

    [Test]
    public async Task ChoosingAnAlternative_ReplacesThePlaceAndKeepsTheDayAndTime()
    {
        await AddPlaceAsync("senso", "Senso-ji", day: 2, "10:00", "11:30");
        await ActivityItem("Senso-ji").GetByTestId("find-alternative").ClickAsync();
        await AlternativesDialog().GetByTestId("alternative-reason-other").ClickAsync();

        await Alternative("Edo Shitamachi Traditional Crafts Museum").GetByTestId("choose-alternative").ClickAsync();

        await Expect(AlternativesDialog()).ToHaveCountAsync(0);
        await Expect(ActivityNames(day: 2)).ToHaveTextAsync(["Edo Shitamachi Traditional Crafts Museum"]);
        var replaced = ActivityItem("Edo Shitamachi Traditional Crafts Museum");
        await Expect(replaced.GetByTestId("activity-time")).ToHaveTextAsync("10:00 – 11:30");
        await Expect(replaced.GetByTestId("activity-address")).ToHaveTextAsync("2 Chome-22-13 Asakusa, Taito City, Tokyo, Japan");

        await Page.ReloadAsync();

        await Expect(ActivityNames(day: 2)).ToHaveTextAsync(["Edo Shitamachi Traditional Crafts Museum"]);
    }

    [Test]
    public async Task Cancelling_ChangesNothing()
    {
        await AddPlaceAsync("senso", "Senso-ji", day: 1, "10:00", "11:30");
        await ActivityItem("Senso-ji").GetByTestId("find-alternative").ClickAsync();
        await AlternativesDialog().GetByTestId("alternative-reason-closed").ClickAsync();
        await Expect(AlternativesDialog().GetByTestId("alternative").First).ToBeVisibleAsync();

        await AlternativesDialog().GetByTestId("cancel-alternatives").ClickAsync();

        await Expect(AlternativesDialog()).ToHaveCountAsync(0);
        await Expect(ActivityNames(day: 1)).ToHaveTextAsync(["Senso-ji"]);
        await Expect(Page.GetByTestId("activity-dialog")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task CustomActivity_HasNoAlternativeButton()
    {
        await AddActivityAsync("Free time", day: 1, "15:00", "16:00");

        await Expect(ActivityItem("Free time").GetByTestId("find-alternative")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task InChinese_AsksForTheReasonInChinese()
    {
        await AddPlaceAsync("senso", "Senso-ji", day: 1, "10:00", "11:30");
        await Page.GetByTestId("bottom-nav").GetByTestId("language-zh-TW").ClickAsync();

        await ActivityItem("Senso-ji").GetByTestId("find-alternative").ClickAsync();

        await Expect(AlternativesDialog().GetByRole(AriaRole.Heading)).ToHaveTextAsync("取代「Senso-ji」");
        await Expect(AlternativesDialog().Locator("[data-testid^='alternative-reason-']"))
            .ToHaveTextAsync(["店家沒開", "下雨", "換點別的"]);

        await AlternativesDialog().GetByTestId("alternative-reason-raining").ClickAsync();

        await Expect(Alternative("Sumida Aquarium").GetByTestId("choose-alternative")).ToHaveTextAsync("換成這裡");
    }

    [Test]
    public async Task SearchingOwnPlace_ReplacesTheActivity()
    {
        await AddPlaceAsync("senso", "Senso-ji", day: 1, "10:00", "11:30");
        await ActivityItem("Senso-ji").GetByTestId("find-alternative").ClickAsync();

        var search = AlternativesDialog().GetByTestId("alternative-search");
        await search.GetByTestId("place-search-input").FillAsync("tokyo tower");
        await Page.GetByTestId("place-option").Filter(new() { HasText = "Tokyo Tower" }).ClickAsync();
        await search.GetByTestId("choose-searched-place").ClickAsync();

        await Expect(AlternativesDialog()).ToBeHiddenAsync();
        await Expect(ActivityNames(1)).ToHaveTextAsync(["Tokyo Tower"]);
        await Expect(ActivityItem("Tokyo Tower")).ToContainTextAsync("10:00");
    }

    private ILocator AlternativesDialog() => Page.GetByTestId("alternatives-dialog");

    private ILocator Alternative(string name) =>
        AlternativesDialog().GetByTestId("alternative").Filter(new() { HasText = name });
}
