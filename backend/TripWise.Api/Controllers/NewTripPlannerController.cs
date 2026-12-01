using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TripWise.Application.Dtos;
using TripWise.Application.Planning;

namespace TripWise.Api.Controllers;

[ApiController]
[Route("api/planner")]
public class NewTripPlannerController(PlannerService plannerService, PlannerConversationService conversations) : ControllerBase
{
    [HttpGet("conversation")]
    public async Task<ActionResult<PlannerConversationDto>> GetConversation(CancellationToken cancellationToken)
    {
        return await conversations.GetAsync(null, cancellationToken);
    }

    [HttpPut("conversation")]
    public async Task<IActionResult> SaveConversation(PlannerConversationDto conversation, CancellationToken cancellationToken)
    {
        await conversations.SaveAsync(null, conversation, cancellationToken);

        return NoContent();
    }

    [HttpPost("messages")]
    [EnableRateLimiting(PlannerRateLimiting.Policy)]
    public async Task<ActionResult<PlanReplyDto>> Send(PlanRequestDto request, CancellationToken cancellationToken)
    {
        return await plannerService.PlanNewTripAsync(request, cancellationToken);
    }

    [HttpPost("trips")]
    public async Task<ActionResult<TripDto>> Create(ApplyNewTripPlanDto plan, CancellationToken cancellationToken)
    {
        var trip = await plannerService.ApplyNewTripAsync(plan, cancellationToken);

        return Created($"/api/trips/{trip.Id}", trip);
    }
}
