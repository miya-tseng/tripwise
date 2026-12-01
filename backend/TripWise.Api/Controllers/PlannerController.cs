using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TripWise.Application.Dtos;
using TripWise.Application.Planning;

namespace TripWise.Api.Controllers;

[ApiController]
[Route("api/trips/{tripId:guid}/planner")]
public class PlannerController(PlannerService plannerService) : ControllerBase
{
    [HttpPost("messages")]
    [EnableRateLimiting(PlannerRateLimiting.Policy)]
    public async Task<ActionResult<PlanReplyDto>> Send(Guid tripId, PlanRequestDto request, CancellationToken cancellationToken)
    {
        return await plannerService.PlanAsync(tripId, request, cancellationToken);
    }

    [HttpPost("apply")]
    public async Task<IActionResult> Apply(Guid tripId, ApplyPlanDto plan, CancellationToken cancellationToken)
    {
        await plannerService.ApplyAsync(tripId, plan, cancellationToken);

        return NoContent();
    }
}
