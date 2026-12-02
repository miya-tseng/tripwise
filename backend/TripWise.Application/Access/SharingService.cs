using TripWise.Application.Dtos;
using TripWise.Domain;

namespace TripWise.Application.Access;

public class SharingService(ITripRepository repository, ICurrentUser currentUser, IUserDirectory users)
{
    public async Task<TripAccessDto> AccessAsync(Guid tripId, CancellationToken cancellationToken = default)
    {
        var trip = await repository.GetRequiredAsync(tripId, cancellationToken);
        return new TripAccessDto { Role = trip.RoleOf(currentUser.RequiredId) ?? throw new TripNotFoundException(tripId) };
    }

    public async Task<IReadOnlyList<TripMemberDto>> MembersAsync(Guid tripId, CancellationToken cancellationToken = default)
    {
        var trip = await repository.GetRequiredAsync(tripId, cancellationToken);
        var people = await users.FindAsync(trip.Members.Select(member => member.UserId), cancellationToken);
        var you = currentUser.RequiredId;

        return trip.Members
            .OrderBy(member => member.Role)
            .ThenBy(member => people.GetValueOrDefault(member.UserId)?.Name)
            .Select(member => new TripMemberDto
            {
                UserId = member.UserId,
                Name = people.GetValueOrDefault(member.UserId)?.Name ?? string.Empty,
                Email = people.GetValueOrDefault(member.UserId)?.Email ?? string.Empty,
                Role = member.Role,
                IsYou = member.UserId == you,
            })
            .ToList();
    }

    public async Task ChangeRoleAsync(Guid tripId, Guid userId, MemberRoleDto input, CancellationToken cancellationToken = default)
    {
        var trip = await OwnedTripAsync(tripId, cancellationToken);
        trip.ChangeMemberRole(userId, input.Role!.Value);
        await repository.UpdateAsync(trip, cancellationToken);
    }

    public async Task RemoveAsync(Guid tripId, Guid userId, CancellationToken cancellationToken = default)
    {
        var trip = await repository.GetRequiredAsync(tripId, cancellationToken);

        if (userId != currentUser.RequiredId)
        {
            EnsureOwner(trip);
        }

        trip.RemoveMember(userId);
        await repository.UpdateAsync(trip, cancellationToken);
    }

    public async Task<InviteDto?> InviteAsync(Guid tripId, CancellationToken cancellationToken = default)
    {
        var trip = await OwnedTripAsync(tripId, cancellationToken);
        return trip.InviteToken is null ? null : new InviteDto { Token = trip.InviteToken, Role = trip.InviteRole };
    }

    public async Task<InviteDto> CreateInviteAsync(Guid tripId, MemberRoleDto input, CancellationToken cancellationToken = default)
    {
        var trip = await OwnedTripAsync(tripId, cancellationToken);
        var token = trip.CreateInvite(input.Role!.Value);
        await repository.UpdateAsync(trip, cancellationToken);
        return new InviteDto { Token = token, Role = trip.InviteRole };
    }

    public async Task DisableInviteAsync(Guid tripId, CancellationToken cancellationToken = default)
    {
        var trip = await OwnedTripAsync(tripId, cancellationToken);
        trip.DisableInvite();
        await repository.UpdateAsync(trip, cancellationToken);
    }

    public async Task<InvitePreviewDto> PreviewInviteAsync(string token, CancellationToken cancellationToken = default)
    {
        var trip = await repository.GetByInviteTokenAsync(token, cancellationToken) ?? throw new InviteNotFoundException();

        return new InvitePreviewDto
        {
            TripId = trip.Id,
            TripName = trip.Name,
            StartDate = trip.Period.Start,
            EndDate = trip.Period.End,
            Role = trip.InviteRole,
        };
    }

    public async Task<JoinedTripDto> AcceptInviteAsync(string token, CancellationToken cancellationToken = default)
    {
        var trip = await repository.GetByInviteTokenAsync(token, cancellationToken) ?? throw new InviteNotFoundException();
        var role = trip.Join(token, currentUser.RequiredId);
        await repository.UpdateAsync(trip, cancellationToken);
        return new JoinedTripDto { TripId = trip.Id, Role = role };
    }

    private async Task<Trip> OwnedTripAsync(Guid tripId, CancellationToken cancellationToken)
    {
        var trip = await repository.GetRequiredAsync(tripId, cancellationToken);
        EnsureOwner(trip);
        return trip;
    }

    private void EnsureOwner(Trip trip)
    {
        if (trip.RoleOf(currentUser.RequiredId) != TripRole.Owner)
        {
            throw new TripAccessDeniedException(ErrorCodes.TripOwnerOnly, "Only the owner of the trip can do this.");
        }
    }
}
