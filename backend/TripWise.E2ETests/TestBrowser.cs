using Microsoft.Playwright;

namespace TripWise.E2ETests;

public sealed record TestUser(string Name, string Email, string Password);

public static class TestBrowser
{
    public const string Password = "E2e-Strong-Passw0rd!";

    private const string Script = """
        if (!localStorage.getItem('tripwise.locale')) {
          localStorage.setItem('tripwise.locale', 'en');
        }
        document.addEventListener('DOMContentLoaded', () => {
          const style = document.createElement('style');
          style.textContent = '#__vue-devtools-container__ { display: none !important; }';
          document.head.appendChild(style);
        });
        """;

    public static async Task<TestUser> PrepareAsync(IBrowserContext context)
    {
        await UseEnglishAsync(context);
        return await RegisterAsync(context.APIRequest);
    }

    public static Task UseEnglishAsync(IBrowserContext context) => context.AddInitScriptAsync(Script);

    public static TestUser NewUser(string name = "E2E Traveller") =>
        new(name, $"e2e-{Guid.NewGuid():N}@example.test", Password);

    public static async Task<TestUser> RegisterAsync(IAPIRequestContext api, string name = "E2E Traveller")
    {
        var user = NewUser(name);
        var response = await api.PostAsync("/api/auth/register", new()
        {
            DataObject = new { email = user.Email, password = user.Password, name = user.Name },
        });
        Assert.That(response.Ok, Is.True, await response.TextAsync());
        return user;
    }

    public static async Task SignInAsync(IAPIRequestContext api, TestUser user)
    {
        var response = await api.PostAsync("/api/auth/login", new()
        {
            DataObject = new { email = user.Email, password = user.Password },
        });
        Assert.That(response.Ok, Is.True, await response.TextAsync());
    }

    public static Task SignOutAsync(IAPIRequestContext api) => api.PostAsync("/api/auth/logout");

    public static Task ClearNewTripChatAsync(IAPIRequestContext api) =>
        api.PutAsync("/api/planner/conversation", new() { DataObject = new { messages = Array.Empty<object>() } });
}
