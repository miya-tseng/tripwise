using Microsoft.AspNetCore.Diagnostics;
using TripWise.Application.Planning;
using TripWise.Domain;

namespace TripWise.Api.Middleware;

public class DomainExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DomainException domainException)
        {
            return false;
        }

        var (status, title) = exception switch
        {
            ActivityOverlapException => (StatusCodes.Status409Conflict, "Activity overlap"),
            TripDatesConflictException => (StatusCodes.Status409Conflict, "Trip dates conflict"),
            TripNotFoundException => (StatusCodes.Status404NotFound, "Trip not found"),
            ActivityNotFoundException => (StatusCodes.Status404NotFound, "Activity not found"),
            StayOverlapException => (StatusCodes.Status409Conflict, "Stay overlap"),
            StayNotFoundException => (StatusCodes.Status404NotFound, "Stay not found"),
            ChecklistItemNotFoundException => (StatusCodes.Status404NotFound, "Checklist item not found"),
            PlannerLimitReachedException => (StatusCodes.Status429TooManyRequests, "Planner limit reached"),
            _ => (StatusCodes.Status400BadRequest, "Business rule violation"),
        };

        httpContext.Response.StatusCode = status;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Title = title,
                Detail = exception.Message,
                Status = status,
                Extensions =
                {
                    ["code"] = domainException.Code,
                    ["arguments"] = domainException.Arguments,
                },
            },
        });
    }
}
