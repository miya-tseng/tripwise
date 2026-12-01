using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;

namespace TripWise.E2ETests;

[Parallelizable(ParallelScope.Self)]
public class LanguageTests : PageTest
{
    private static readonly string BaseUrl =
        Environment.GetEnvironmentVariable("E2E_BASE_URL") ?? "http://localhost:5173";

    public override BrowserNewContextOptions ContextOptions() => new() { BaseURL = BaseUrl };

    [SetUp]
    public async Task OpenHomePage()
    {
        await TestBrowser.PrepareAsync(Context);
        await Page.GotoAsync("/");
    }

    [Test]
    public async Task SwitchingToChinese_TranslatesThePageAndIsRemembered()
    {
        var nav = Page.GetByTestId("app-nav");
        await Expect(nav.GetByTestId("nav-all-trips")).ToContainTextAsync("All trips");

        await nav.GetByTestId("language-zh-TW").ClickAsync();

        await Expect(nav.GetByTestId("nav-all-trips")).ToContainTextAsync("所有行程");
        await Expect(nav.GetByTestId("language-zh-TW")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(Page.Locator("html")).ToHaveAttributeAsync("lang", "zh-TW");

        await Page.ReloadAsync();

        await Expect(nav.GetByTestId("nav-all-trips")).ToContainTextAsync("所有行程");

        await nav.GetByTestId("language-en").ClickAsync();

        await Expect(nav.GetByTestId("nav-all-trips")).ToContainTextAsync("All trips");
    }
}
