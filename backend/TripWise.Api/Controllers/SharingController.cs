using Microsoft.AspNetCore.Mvc;
using TripWise.Api.Access;
using TripWise.Application.Access;
using TripWise.Application.Dtos;

namespace TripWise.Api.Controllers;

[ApiController]
[Route("api/trips/{tripId:guid}")]
public class SharingController(SharingService sharing) : ControllerBase
{
    [HttpGet("access")]
    public Task<TripAccessDto> Access(Guid tripId, CancellationToken cancellationToken) =>
        sharing.AccessAsync(tripId, cancellationToken);

    [HttpGet("members")]
    public Task<IReadOnlyList<TripMemberDto>> Members(Guid tripId, CancellationToken cancellationToken) =>
        sharing.MembersAsync(tripId, cancellationToken);

    [TripOwnerOnly]
    [HttpPut("members/{userId:guid}")]
    public async Task<IActionResult> ChangeRole(Guid tripId, Guid userId, MemberRoleDto input, CancellationToken cancellationToken)
    {
        await sharing.ChangeRoleAsync(tripId, userId, input, cancellationToken);
        return NoContent();
    }

    [ViewersAllowed]
    [HttpDelete("members/{userId:guid}")]
    public async Task<IActionResult> Remove(Guid tripId, Guid userId, CancellationToken cancellationToken)
    {
        await sharing.RemoveAsync(tripId, userId, cancellationToken);
        return NoContent();
    }

    [TripOwnerOnly]
    [HttpGet("invite")]
    public async Task<ActionResult<InviteDto>> Invite(Guid tripId, CancellationToken cancellationToken)
    {
        var invite = await sharing.InviteAsync(tripId, cancellationToken);
        return invite is null ? NoContent() : invite;
    }

    [TripOwnerOnly]
    [HttpPost("invite")]
    public Task<InviteDto> CreateInvite(Guid tripId, MemberRoleDto input, CancellationToken cancellationToken) =>
        sharing.CreateInviteAsync(tripId, input, cancellationToken);

    [TripOwnerOnly]
    [HttpDelete("invite")]
    public async Task<IActionResult> DisableInvite(Guid tripId, CancellationToken cancellationToken)
    {
        await sharing.DisableInviteAsync(tripId, cancellationToken);
        return NoContent();
    }
}
