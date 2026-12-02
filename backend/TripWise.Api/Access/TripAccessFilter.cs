using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using TripWise.Application.Access;
using TripWise.Domain;

namespace TripWise.Api.Access;

public class TripAccessFilter(ITripAccess access, ICurrentUser currentUser) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (TripIdOf(context) is not { } tripId)
        {
            await next();
            return;
        }

        var role = await access.RoleAsync(tripId, currentUser.RequiredId, context.HttpContext.RequestAborted)
            ?? throw new TripNotFoundException(tripId);
        var metadata = context.ActionDescriptor.EndpointMetadata;

        if (metadata.OfType<TripOwnerOnlyAttribute>().Any() && role != TripRole.Owner)
        {
            throw new TripAccessDeniedException(ErrorCodes.TripOwnerOnly, "Only the owner of the trip can do this.");
        }

        var reads = HttpMethods.IsGet(context.HttpContext.Request.Method)
            || HttpMethods.IsHead(context.HttpContext.Request.Method)
            || metadata.OfType<ViewersAllowedAttribute>().Any();

        if (!reads && role == TripRole.Viewer)
        {
            throw new TripAccessDeniedException(ErrorCodes.TripReadOnly, "You can only view this trip.");
        }

        await next();
    }

    private static Guid? TripIdOf(ActionExecutingContext context)
    {
        var values = context.RouteData.Values;

        if (values.TryGetValue("tripId", out var tripId) && Guid.TryParse(tripId?.ToString(), out var parsed))
        {
            return parsed;
        }

        return context.ActionDescriptor is ControllerActionDescriptor { ControllerName: "Trips" }
            && values.TryGetValue("id", out var id) && Guid.TryParse(id?.ToString(), out var tripGuid)
                ? tripGuid
                : null;
    }
}
