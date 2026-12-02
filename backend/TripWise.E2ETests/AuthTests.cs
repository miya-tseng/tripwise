using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;

namespace TripWise.E2ETests;

[Parallelizable(ParallelScope.Self)]
public class AuthTests : PageTest
{
    private static readonly string BaseUrl =
        Environment.GetEnvironmentVariable("E2E_BASE_URL") ?? "http://localhost:5173";

    public override BrowserNewContextOptions ContextOptions() => new() { BaseURL = BaseUrl };

    [SetUp]
    public Task UseEnglish() => TestBrowser.UseEnglishAsync(Context);

    [Test]
    public async Task SignedOutVisitor_IsSentToSignIn()
    {
        await Page.GotoAsync("/trips");

        await Expect(Page).ToHaveURLAsync(new Regex(@"/login\?returnUrl=(%2F|/)trips$"));
        await Expect(Page.GetByTestId("login-page")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Register_SignOut_AndSignInAgain()
    {
        var user = TestBrowser.NewUser("Mia Chen");
        await Page.GotoAsync("/");
        await Expect(Page).ToHaveURLAsync(new Regex("/login$"));

        await Page.GetByTestId("auth-mode-register").ClickAsync();
        await Page.GetByTestId("auth-name").FillAsync(user.Name);
        await Page.GetByTestId("auth-email").FillAsync(user.Email);
        await Page.GetByTestId("auth-password").FillAsync(user.Password);
        await Page.GetByTestId("auth-submit").ClickAsync();

        await Expect(Page.GetByTestId("app-bar")).ToBeVisibleAsync();
        var account = Page.GetByTestId("app-nav").GetByTestId("account-menu");
        await Expect(account).ToContainTextAsync("Mia Chen");

        await account.ClickAsync();
        await Expect(Page.GetByTestId("app-nav").GetByTestId("account-email")).ToHaveTextAsync(user.Email);
        await Page.RunAndWaitForRequestFinishedAsync(
            () => Page.GetByTestId("app-nav").GetByTestId("sign-out").ClickAsync(),
            new() { Predicate = request => request.ResourceType == "document" && request.Url.EndsWith("/login") });
        await Expect(Page).ToHaveURLAsync(new Regex("/login$"));

        await Page.GotoAsync("/trips");
        await Expect(Page).ToHaveURLAsync(new Regex(@"/login\?returnUrl=(%2F|/)trips$"));

        await Page.GetByTestId("auth-email").FillAsync(user.Email);
        await Page.GetByTestId("auth-password").FillAsync(user.Password);
        await Page.GetByTestId("auth-submit").ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/trips$"));
        await Expect(Page.GetByTestId("app-nav").GetByTestId("account-menu")).ToContainTextAsync("Mia Chen");
    }

    [Test]
    public async Task WrongPassword_ShowsAnError()
    {
        var user = await TestBrowser.RegisterAsync(Context.APIRequest);
        await TestBrowser.SignOutAsync(Context.APIRequest);
        await Page.GotoAsync("/login");

        await Page.GetByTestId("auth-email").FillAsync(user.Email);
        await Page.GetByTestId("auth-password").FillAsync("not-the-password");
        await Page.GetByTestId("auth-submit").ClickAsync();

        await Expect(Page.GetByTestId("auth-error")).ToHaveTextAsync("The email or password is incorrect.");
        await Expect(Page).ToHaveURLAsync(new Regex("/login$"));
    }

    [Test]
    public async Task RegisteringATakenEmail_ShowsAnError()
    {
        var user = await TestBrowser.RegisterAsync(Context.APIRequest);
        await TestBrowser.SignOutAsync(Context.APIRequest);
        await Page.GotoAsync("/login");

        await Page.GetByTestId("auth-mode-register").ClickAsync();
        await Page.GetByTestId("auth-name").FillAsync("Someone else");
        await Page.GetByTestId("auth-email").FillAsync(user.Email);
        await Page.GetByTestId("auth-password").FillAsync(user.Password);
        await Page.GetByTestId("auth-submit").ClickAsync();

        await Expect(Page.GetByTestId("auth-error")).ToContainTextAsync("already exists");
    }
}
