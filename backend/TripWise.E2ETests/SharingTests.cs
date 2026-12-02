using Microsoft.Playwright;

namespace TripWise.E2ETests;

[Parallelizable(ParallelScope.Self)]
public class SharingTests : SchedulePageTest
{
    private readonly List<IBrowserContext> _guestContexts = [];
    private IAPIRequestContext? _ownerApi;

    [TearDown]
    public async Task CloseGuestsAndDeleteSharedTrip()
    {
        foreach (var context in _guestContexts)
        {
            try
            {
                await context.CloseAsync();
            }
            catch (PlaywrightException)
            {
            }
        }

        _guestContexts.Clear();

        if (_ownerApi is not null)
        {
            await _ownerApi.DeleteAsync($"/api/trips/{TripId}");
            await _ownerApi.DisposeAsync();
            _ownerApi = null;
        }
    }

    [Test]
    public async Task ViewerLink_LetsASecondUserSeeButNotEdit()
    {
        await Page.GetByTestId("share-trip").ClickAsync();
        var dialog = Page.GetByTestId("share-dialog");
        await Expect(dialog.GetByTestId("member")).ToContainTextAsync(User.Name);

        await dialog.GetByTestId("create-invite").ClickAsync();
        var url = await dialog.GetByTestId("invite-url").InputValueAsync();
        Assert.That(url, Does.Contain("/join/"));

        var guest = await NewGuestPageAsync("Guest Viewer");
        await guest.GotoAsync(new Uri(url).PathAndQuery);
        await Expect(guest.GetByTestId("join-trip-name")).ToHaveTextAsync(TripName);
        await Expect(guest.GetByTestId("join-role")).ToContainTextAsync("Viewer");
        await guest.GetByTestId("join-trip").ClickAsync();

        await Expect(guest.GetByRole(AriaRole.Heading, new() { Name = TripName })).ToBeVisibleAsync();
        await Expect(guest.GetByTestId("view-only-badge")).ToBeVisibleAsync();
        await Expect(guest.GetByTestId("add-activity")).ToHaveCountAsync(0);
        await Expect(guest.GetByTestId("edit-trip")).ToHaveCountAsync(0);
        await Expect(guest.GetByTestId("add-to-day")).ToHaveCountAsync(0);
        await Expect(guest.GetByTestId("add-stay")).ToHaveCountAsync(0);
        await Expect(guest.GetByTestId("fab")).ToHaveCountAsync(0);
        await Expect(guest.GetByTestId("share-trip")).ToContainTextAsync("Members");

        await Page.GetByTestId("close-share-dialog").ClickAsync();
        await Page.GetByTestId("share-trip").ClickAsync();
        await Expect(dialog.GetByTestId("member").Filter(new() { HasText = "Guest Viewer" }))
            .ToContainTextAsync("Viewer");
    }

    [Test]
    public async Task EditorLink_LetsASecondUserAddAnActivity()
    {
        var token = await CreateInviteAsync("Editor");
        _ownerApi = await SignedInApiAsync(User);

        await TestBrowser.SignOutAsync(Context.APIRequest);
        await TestBrowser.RegisterAsync(Context.APIRequest, "Guest Editor");

        await Page.GotoAsync($"/join/{token}");
        await Expect(Page.GetByTestId("join-role")).ToContainTextAsync("Editor");
        await Page.GetByTestId("join-trip").ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = TripName })).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("view-only-badge")).ToHaveCountAsync(0);

        await AddActivityAsync("Guest picks ramen", day: 1, "12:00", "13:00");

        await Expect(ActivityNames(day: 1)).ToHaveTextAsync(["Guest picks ramen"]);
        var schedule = await _ownerApi.GetAsync($"/api/trips/{TripId}/schedule");
        Assert.That(await schedule.TextAsync(), Does.Contain("Guest picks ramen"));
    }

    [Test]
    public async Task RemovingAMember_TakesAccessAway()
    {
        var token = await CreateInviteAsync("Viewer");
        var guest = await NewGuestPageAsync("Guest Removed");
        var accepted = await guest.APIRequest.PostAsync($"/api/invites/{token}/accept");
        Assert.That(accepted.Ok, Is.True, await accepted.TextAsync());

        await guest.GotoAsync($"/trips/{TripId}");
        await Expect(guest.GetByRole(AriaRole.Heading, new() { Name = TripName })).ToBeVisibleAsync();

        await Page.GetByTestId("share-trip").ClickAsync();
        var member = Page.GetByTestId("share-dialog").GetByTestId("member")
            .Filter(new() { HasText = "Guest Removed" });
        await member.GetByTestId("remove-member").ClickAsync();
        await Page.GetByTestId("confirm-button").ClickAsync();
        await Expect(member).ToHaveCountAsync(0);

        await guest.ReloadAsync();
        await Expect(guest.GetByTestId("load-error")).ToBeVisibleAsync();
        await Expect(guest.GetByRole(AriaRole.Heading, new() { Name = TripName })).ToHaveCountAsync(0);
    }

    private async Task<string> CreateInviteAsync(string role)
    {
        var response = await Page.APIRequest.PostAsync($"/api/trips/{TripId}/invite", new()
        {
            DataObject = new { role },
        });
        Assert.That(response.Ok, Is.True, await response.TextAsync());
        var invite = await response.JsonAsync();
        return invite!.Value.GetProperty("token").GetString()!;
    }

    private async Task<IPage> NewGuestPageAsync(string name)
    {
        var context = await Browser.NewContextAsync(ContextOptions());
        _guestContexts.Add(context);
        await TestBrowser.UseEnglishAsync(context);
        await TestBrowser.RegisterAsync(context.APIRequest, name);
        return await context.NewPageAsync();
    }

    private async Task<IAPIRequestContext> SignedInApiAsync(TestUser user)
    {
        var api = await Playwright.APIRequest.NewContextAsync(new() { BaseURL = BaseUrl });
        await TestBrowser.SignInAsync(api, user);
        return api;
    }
}
