using Microsoft.AspNetCore.Mvc;
using TripWise.Application.Dtos;
using TripWise.Application.Travel;

namespace TripWise.Api.Controllers;

[ApiController]
[Route("api/trips/{tripId:guid}")]
public class TravelController(TravelService travelService) : ControllerBase
{
    [HttpGet("travel")]
    public async Task<ActionResult<IReadOnlyList<TravelLegDto>>> GetLegs(Guid tripId, CancellationToken cancellationToken)
    {
        return Ok(await travelService.GetLegsAsync(tripId, cancellationToken));
    }

    [HttpPut("activities/{activityId:guid}/arrival-mode")]
    public async Task<IActionResult> SetArrivalMode(Guid tripId, Guid activityId, ArrivalModeDto input, CancellationToken cancellationToken)
    {
        await travelService.SetArrivalModeAsync(tripId, activityId, input, cancellationToken);

        return NoContent();
    }
}
