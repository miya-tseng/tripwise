using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TripWise.Application.Planning;
using TripWise.Application.Services;
using TripWise.Application.Travel;

namespace TripWise.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<TripService>();
        services.AddScoped<ActivityService>();
        services.AddScoped<StayService>();
        services.AddScoped<OverviewService>();
        services.AddScoped<ChecklistService>();
        services.AddScoped<PlaceResolver>();
        services.AddScoped<ExchangeRateService>();
        services.AddScoped<PlaceService>();
        services.AddScoped<SuggestionService>();
        services.AddScoped<AlternativeService>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<PlannerTravel>();
        services.AddScoped<PlannerTools>();
        services.AddScoped<IPlannerPageContext, PlannerPageContext>();
        services.TryAddSingleton(new PlannerLimits());
        services.AddSingleton<PlannerBudget>();
        services.AddScoped<PlannerService>();
        services.AddScoped<PlannerConversationService>();
        services.AddScoped<TravelService>();
        services.AddScoped<Access.SharingService>();
        services.AddScoped<BestRouteService>();
        services.AddScoped<PlaceLinkService>();

        return services;
    }
}
