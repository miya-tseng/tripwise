using Reqnroll;
using Reqnroll.BoDi;

namespace TripWise.IntegrationTests.Support;

[Binding]
public class Hooks(IObjectContainer container)
{
    private static TripWiseApiFactory _factory = null!;

    [BeforeTestRun]
    public static async Task StartApi()
    {
        _factory = new TripWiseApiFactory();
        await _factory.InitializeAsync();
    }

    [AfterTestRun]
    public static async Task StopApi()
    {
        await _factory.DisposeAsync();
    }

    [BeforeScenario]
    public void RegisterHttpClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestClientAddressStartupFilter.Header, TestClientAddressStartupFilter.NewAddress());
        var user = new ScenarioUser();
        client.DefaultRequestHeaders.Add(TestAuthHandler.Header, user.Id.ToString());
        container.RegisterInstanceAs(user);
        container.RegisterInstanceAs(client, dispose: true);
        container.RegisterInstanceAs(_factory);
        _factory.ExchangeRates.Available = true;
        _factory.PlaceSearch.Reset();
        _factory.Suggestions.Reset();
        _factory.Planner.Reset();
        _factory.Routes.Reset();
        _factory.ResetPlannerBudget();
    }
}
