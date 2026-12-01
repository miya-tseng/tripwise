using Microsoft.AspNetCore.Mvc;
using TripWise.Application.Alternatives;
using TripWise.Application.Dtos;
using TripWise.Application.Services;

namespace TripWise.Api.Controllers;

[ApiController]
[Route("api/trips/{tripId:guid}/activities/{id:guid}")]
public class ActivityAlternativesController(
    AlternativeService alternativeService,
    ActivityService activityService) : ControllerBase
{
    [HttpGet("alternatives")]
    public async Task<ActionResult<IReadOnlyList<AlternativeDto>>> GetAlternatives(
        Guid tripId,
        Guid id,
        [FromQuery] AlternativeReason reason,
        CancellationToken cancellationToken)
    {
        var alternatives = await alternativeService.FindAsync(tripId, id, reason, cancellationToken);

        return Ok(alternatives);
    }

    [HttpGet("alternatives/center")]
    public async Task<IActionResult> GetCenter(Guid tripId, Guid id, CancellationToken cancellationToken)
    {
        var center = await alternativeService.CenterAsync(tripId, id, cancellationToken);

        return center is null ? NoContent() : Ok(center);
    }

    [HttpPut("place")]
    public async Task<ActionResult<ActivityDto>> ReplacePlace(
        Guid tripId,
        Guid id,
        ReplaceActivityPlaceDto dto,
        CancellationToken cancellationToken)
    {
        return await activityService.ReplacePlaceAsync(tripId, id, dto, cancellationToken);
    }
}
