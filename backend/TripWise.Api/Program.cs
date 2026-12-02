using Microsoft.AspNetCore.HttpOverrides;
using TripWise.Api;
using TripWise.Api.Access;
using TripWise.Api.Mail;
using TripWise.Api.Middleware;
using TripWise.Application;
using TripWise.Application.Planning;
using TripWise.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers(options => options.Filters.AddService<TripAccessFilter>())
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
builder.Services.AddTripWiseAuth(builder.Configuration);
builder.Services.AddTripWiseMail(builder.Configuration);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
    options.ForwardedHeaders = ForwardedHeaders.XForwardedHost | ForwardedHeaders.XForwardedProto);

var app = builder.Build();

app.UseForwardedHeaders();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

app.Run();
