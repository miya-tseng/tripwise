using Microsoft.AspNetCore.Mvc;
using TripWise.Api.Access;
using Microsoft.AspNetCore.RateLimiting;
using TripWise.Application.Dtos;
using TripWise.Application.Planning;

namespace TripWise.Api.Controllers;

[ApiController]
[Route("api/trips/{tripId:guid}/planner")]
public class PlannerController(PlannerService plannerService, PlannerConversationService conversations) : ControllerBase
{
    [HttpGet("conversation")]
    public async Task<ActionResult<PlannerConversationDto>> GetConversation(Guid tripId, CancellationToken cancellationToken)
    {
        return await conversations.GetAsync(tripId, cancellationToken);
    }

    [ViewersAllowed]
    [HttpPut("conversation")]
    public async Task<IActionResult> SaveConversation(Guid tripId, PlannerConversationDto conversation, CancellationToken cancellationToken)
    {
        await conversations.SaveAsync(tripId, conversation, cancellationToken);

        return NoContent();
    }

    [ViewersAllowed]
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
