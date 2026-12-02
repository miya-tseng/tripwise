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

    [Test]
    public async Task ForgottenPassword_IsResetFromTheEmailedLink()
    {
        if (MailLog.Path is null)
        {
            Assert.Ignore("Set E2E_MAIL_LOG to the API log, as scripts/e2e.sh does, to read the reset email.");
        }

        var user = await TestBrowser.RegisterAsync(Context.APIRequest, "Mia Chen");
        await TestBrowser.SignOutAsync(Context.APIRequest);
        await Page.GotoAsync("/login");

        await Page.GetByTestId("forgot-password").ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/forgot-password$"));
        await Page.GetByTestId("forgot-email").FillAsync(user.Email);
        await Page.GetByTestId("forgot-submit").ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Check your email" })).ToBeVisibleAsync();

        var link = await MailLog.ResetLinkForAsync(user.Email);
        await Page.GotoAsync(new Uri(link).PathAndQuery);
        await Page.GetByTestId("reset-password").FillAsync("A-brand-new-passw0rd");
        await Page.GetByTestId("reset-submit").ClickAsync();

        await Expect(Page.GetByTestId("app-bar")).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("app-nav").GetByTestId("account-menu")).ToContainTextAsync("Mia Chen");

        await TestBrowser.SignOutAsync(Context.APIRequest);
        await TestBrowser.SignInAsync(Context.APIRequest, user with { Password = "A-brand-new-passw0rd" });

        await Page.GotoAsync(new Uri(link).PathAndQuery);
        await Page.GetByTestId("reset-password").FillAsync("Yet-another-passw0rd");
        await Page.GetByTestId("reset-submit").ClickAsync();
        await Expect(Page.GetByTestId("reset-error")).ToHaveTextAsync("This reset link does not work any more. Ask for a new one.");
    }
}
