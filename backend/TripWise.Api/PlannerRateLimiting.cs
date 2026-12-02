using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using TripWise.Application.Planning;
using TripWise.Domain;

namespace TripWise.Api;

public static class PlannerRateLimiting
{
    public const string Policy = "planner";
    public const string PasswordResetPolicy = "password-reset";

    public static IServiceCollection AddPlannerRateLimiting(this IServiceCollection services, PlannerLimits limits)
    {
        return services.AddRateLimiter(options =>
        {
            options.AddPolicy(Policy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                    ?? context.Connection.RemoteIpAddress?.ToString()
                    ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = limits.RequestsPerMinute,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                }));

            options.AddPolicy(PasswordResetPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(15),
                    QueueLimit = 0,
                }));

            options.OnRejected = async (context, cancellationToken) =>
            {
                var response = context.HttpContext.Response;
                response.StatusCode = StatusCodes.Status429TooManyRequests;

                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
                }

                await response.WriteAsJsonAsync(
                    new ProblemDetails
                    {
                        Title = "Too many requests",
                        Detail = "That was too many tries in a short time. Please wait a little and try again.",
                        Status = StatusCodes.Status429TooManyRequests,
                        Extensions = { ["code"] = ErrorCodes.TooManyRequests },
                    },
                    options: null,
                    contentType: "application/problem+json",
                    cancellationToken: cancellationToken);
            };
        });
    }
}
