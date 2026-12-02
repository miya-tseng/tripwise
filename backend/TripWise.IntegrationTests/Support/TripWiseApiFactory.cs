using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using TripWise.Api.Mail;
using TripWise.Application.Currencies;
using TripWise.Application.Places;
using TripWise.Application.Planning;
using TripWise.Application.Suggestions;
using TripWise.Application.Travel;
using TripWise.Infrastructure.Data;

namespace TripWise.IntegrationTests.Support;

public class TripWiseApiFactory : WebApplicationFactory<Program>
{
    private const string TestOrCookieScheme = "TestOrCookie";

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17").Build();

    public TestExchangeRateProvider ExchangeRates { get; } = new();

    public TestPlaceSearch PlaceSearch { get; } = new();

    public TestSuggestionGenerator Suggestions { get; } = new();

    public TestPlannerModel Planner { get; } = new();

    public TestRouteProvider Routes { get; } = new();

    public RecordingMailSender Mail { get; } = new();

    public PlannerBudget PlannerBudget { get; private set; } = null!;

    public void ResetPlannerBudget(int dailyModelCalls = 100_000)
    {
        PlannerBudget = new PlannerBudget(new PlannerLimits { DailyModelCalls = dailyModelCalls }, TimeProvider.System);
    }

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
        builder.UseSetting("Planner:RequestsPerMinute", "10");
        builder.UseSetting("Authentication:Google:ClientId", string.Empty);
        builder.UseSetting("Authentication:Google:ClientSecret", string.Empty);
        builder.ConfigureTestServices(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<IExchangeRateProvider>(ExchangeRates));
            services.Replace(ServiceDescriptor.Singleton<IPlaceSearch>(PlaceSearch));
            services.Replace(ServiceDescriptor.Singleton<ISuggestionGenerator>(Suggestions));
            services.Replace(ServiceDescriptor.Singleton<IPlannerModel>(Planner));
            services.Replace(ServiceDescriptor.Singleton<IRouteProvider>(Routes));
            services.Replace(ServiceDescriptor.Transient(_ => PlannerBudget));
            services.Replace(ServiceDescriptor.Singleton<IMailSender>(Mail));
            services.AddSingleton<IStartupFilter, TestClientAddressStartupFilter>();
            services.AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, null)
                .AddPolicyScheme(TestOrCookieScheme, TestOrCookieScheme, options =>
                {
                    options.ForwardDefaultSelector = context =>
                        context.Request.Headers.ContainsKey(TestAuthHandler.Header)
                            ? TestAuthHandler.SchemeName
                            : IdentityConstants.ApplicationScheme;
                });
            services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.DefaultScheme = TestOrCookieScheme;
                options.DefaultAuthenticateScheme = TestOrCookieScheme;
                options.DefaultChallengeScheme = TestOrCookieScheme;
                options.DefaultForbidScheme = TestOrCookieScheme;
            });
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }
}
