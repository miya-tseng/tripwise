using Microsoft.AspNetCore.Mvc;
using TripWise.Application.Access;
using TripWise.Application.Dtos;

namespace TripWise.Api.Controllers;

[ApiController]
[Route("api/invites/{token}")]
public class InvitesController(SharingService sharing) : ControllerBase
{
    [HttpGet]
    public Task<InvitePreviewDto> Preview(string token, CancellationToken cancellationToken) =>
        sharing.PreviewInviteAsync(token, cancellationToken);

    [HttpPost("accept")]
    public Task<JoinedTripDto> Accept(string token, CancellationToken cancellationToken) =>
        sharing.AcceptInviteAsync(token, cancellationToken);
}
