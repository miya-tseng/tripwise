using Microsoft.Playwright;

namespace TripWise.E2ETests;

public static class TestBrowser
{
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

    public static Task PrepareAsync(IBrowserContext context) => context.AddInitScriptAsync(Script);

    public static Task ClearNewTripChatAsync(IAPIRequestContext api) =>
        api.PutAsync("/api/planner/conversation", new() { DataObject = new { messages = Array.Empty<object>() } });
}
