using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TripWise.Application.Access;
using TripWise.Application.Currencies;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using TripWise.Application.Places;
using TripWise.Application.Planning;
using TripWise.Application.Suggestions;
using TripWise.Application.Travel;
using TripWise.Domain;
using TripWise.Infrastructure.Currencies;
using TripWise.Infrastructure.Data;
using TripWise.Infrastructure.Data.Identity;
using TripWise.Infrastructure.Data.Planning;
using TripWise.Infrastructure.Data.Repositories;
using TripWise.Infrastructure.Places;
using TripWise.Infrastructure.Gemini;
using TripWise.Infrastructure.Planning;
using TripWise.Infrastructure.Suggestions;
using TripWise.Infrastructure.Travel;

namespace TripWise.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Default";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString(ConnectionStringName)));

        services.AddScoped<ITripRepository, TripRepository>();
        services.AddScoped<IPlannerConversationStore, PlannerConversationStore>();
        services.AddScoped<ITripAccess, TripAccess>();
        services.AddScoped<IUserDirectory, UserDirectory>();

        AddExchangeRates(services, configuration);
        AddPlaceSearch(services, configuration);
        AddSuggestions(services, configuration);

        services.AddHealthChecks()
            .AddDbContextCheck<AppDbContext>();

        return services;
    }

    private static void AddExchangeRates(IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(ExchangeRateOptions.SectionName);
        services.Configure<ExchangeRateOptions>(section);
        var exchangeRateOptions = section.Get<ExchangeRateOptions>() ?? new ExchangeRateOptions();

        if (exchangeRateOptions.Provider == ExchangeRateOptions.FakeProvider)
        {
            services.AddSingleton<IExchangeRateProvider, FakeExchangeRateProvider>();
            return;
        }

        services.AddMemoryCache();
        services.AddHttpClient<IExchangeRateProvider, OpenErApiExchangeRateProvider>(client =>
        {
            client.BaseAddress = exchangeRateOptions.BaseUrl;
            client.Timeout = exchangeRateOptions.Timeout;
        });
    }

    private static void AddPlaceSearch(IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(GooglePlacesOptions.SectionName);
        services.Configure<GooglePlacesOptions>(section);
        var placesOptions = section.Get<GooglePlacesOptions>() ?? new GooglePlacesOptions();

        var routesSection = configuration.GetSection(GoogleRoutesOptions.SectionName);
        services.Configure<GoogleRoutesOptions>(routesSection);

        if (!placesOptions.UsesGoogle)
        {
            services.AddSingleton<IPlaceSearch, FakePlaceSearch>();
            services.AddSingleton<IRouteProvider, FakeRouteProvider>();
            return;
        }

        var routesOptions = routesSection.Get<GoogleRoutesOptions>() ?? new GoogleRoutesOptions();
        services.AddMemoryCache();
        services.AddHttpClient<GoogleRouteProvider>(client =>
        {
            client.BaseAddress = routesOptions.BaseUrl;
            client.Timeout = routesOptions.Timeout;
        });
        services.AddScoped<IRouteProvider>(provider => new CachedRouteProvider(
            provider.GetRequiredService<GoogleRouteProvider>(),
            provider.GetRequiredService<IMemoryCache>(),
            provider.GetRequiredService<IOptions<GoogleRoutesOptions>>()));

        services.AddHttpClient<IPlaceSearch, GooglePlaceSearch>(client =>
        {
            client.BaseAddress = placesOptions.BaseUrl;
            client.Timeout = placesOptions.Timeout;
        });
    }

    private static void AddSuggestions(IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(GeminiOptions.SectionName);
        services.Configure<GeminiOptions>(section);
        var geminiOptions = section.Get<GeminiOptions>() ?? new GeminiOptions();

        if (!geminiOptions.UsesGemini)
        {
            services.AddSingleton<ISuggestionGenerator, FakeSuggestionGenerator>();
            services.AddSingleton<IPlannerModel, FakePlannerModel>();
            return;
        }

        services.AddMemoryCache();
        services.AddHttpClient<GeminiClient>(client =>
        {
            client.BaseAddress = geminiOptions.BaseUrl;
            client.Timeout = geminiOptions.Timeout;
        });
        services.AddScoped<GeminiSuggestionGenerator>();
        services.AddScoped<ISuggestionGenerator>(provider => new CachedSuggestionGenerator(
            provider.GetRequiredService<GeminiSuggestionGenerator>(),
            provider.GetRequiredService<IMemoryCache>(),
            provider.GetRequiredService<IOptions<GeminiOptions>>()));
        services.AddScoped<IPlannerModel, GeminiPlannerModel>();
    }
}
