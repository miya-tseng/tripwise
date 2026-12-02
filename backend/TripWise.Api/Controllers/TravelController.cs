using Microsoft.AspNetCore.Mvc;
using TripWise.Api.Access;
using TripWise.Application.Dtos;
using TripWise.Application.Travel;

namespace TripWise.Api.Controllers;

[ApiController]
[Route("api/trips/{tripId:guid}")]
public class TravelController(TravelService travelService, BestRouteService bestRoute) : ControllerBase
{
    [ViewersAllowed]
    [HttpPost("days/{date}/best-route")]
    public async Task<ActionResult<BestRouteDto>> ProposeBestRoute(Guid tripId, DateOnly date, CancellationToken cancellationToken)
    {
        return await bestRoute.ProposeAsync(tripId, date, cancellationToken);
    }

    [HttpPut("days/{date}/times")]
    public async Task<IActionResult> SetDayTimes(Guid tripId, DateOnly date, DayTimesDto input, CancellationToken cancellationToken)
    {
        await bestRoute.SetTimesAsync(tripId, date, input, cancellationToken);

        return NoContent();
    }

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
