using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using TripWise.Application.Currencies;
using TripWise.Application.Places;
using TripWise.Application.Planning;
using TripWise.Application.Suggestions;
using TripWise.Infrastructure.Data;

namespace TripWise.IntegrationTests.Support;

public class TripWiseApiFactory : WebApplicationFactory<Program>
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17").Build();

    public TestExchangeRateProvider ExchangeRates { get; } = new();

    public TestPlaceSearch PlaceSearch { get; } = new();

    public TestSuggestionGenerator Suggestions { get; } = new();

    public TestPlannerModel Planner { get; } = new();

    public async Task InitializeAsync()
    {
        await _database.StartAsync();

        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _database.GetConnectionString());
        builder.ConfigureTestServices(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<IExchangeRateProvider>(ExchangeRates));
            services.Replace(ServiceDescriptor.Singleton<IPlaceSearch>(PlaceSearch));
            services.Replace(ServiceDescriptor.Singleton<ISuggestionGenerator>(Suggestions));
            services.Replace(ServiceDescriptor.Singleton<IPlannerModel>(Planner));
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }
}
