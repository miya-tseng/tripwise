using TripWise.Api;
using TripWise.Api.Middleware;
using TripWise.Application;
using TripWise.Application.Planning;
using TripWise.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options => ApiJsonOptions.Configure(options.JsonSerializerOptions));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = ErrorCodeProblemDetails.AddFallbackCode);
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddExceptionHandler<ExternalServiceExceptionHandler>();

var plannerLimits = builder.Configuration.GetSection(PlannerLimits.SectionName).Get<PlannerLimits>() ?? new PlannerLimits();
builder.Services.AddSingleton(plannerLimits);
builder.Services.AddPlannerRateLimiting(plannerLimits);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseRateLimiter();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
