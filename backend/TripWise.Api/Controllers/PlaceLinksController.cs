using Microsoft.AspNetCore.Mvc;
using TripWise.Application.Dtos;
using TripWise.Application.Services;

namespace TripWise.Api.Controllers;

[ApiController]
[Route("api/trips/{tripId:guid}/activities/link-places")]
public class PlaceLinksController(PlaceLinkService placeLinks) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<LinkedPlacesDto>> LinkMissing(Guid tripId, CancellationToken cancellationToken)
    {
        return await placeLinks.LinkMissingAsync(tripId, cancellationToken);
    }
}
