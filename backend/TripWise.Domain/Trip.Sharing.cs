using System.Security.Cryptography;

namespace TripWise.Domain;

public partial class Trip
{
    public const int InviteTokenLength = 32;

    private readonly List<TripMember> _members = [];
    public IReadOnlyCollection<TripMember> Members => _members.AsReadOnly();

    public string? InviteToken { get; private set; }
    public TripRole InviteRole { get; private set; } = TripRole.Viewer;

    public bool HasMembers => _members.Count > 0;

    public TripRole? RoleOf(Guid userId) =>
        _members.FirstOrDefault(member => member.UserId == userId)?.Role;

    public void MakeOwner(Guid userId)
    {
        if (_members.Any(member => member.Role == TripRole.Owner))
        {
            throw new DomainException("The trip already has an owner.", ErrorCodes.TripOwnerOnly);
        }

        var existing = _members.FirstOrDefault(member => member.UserId == userId);

        if (existing is null)
        {
            _members.Add(TripMember.Create(userId, TripRole.Owner));
        }
        else
        {
            existing.ChangeRole(TripRole.Owner);
        }
    }

    public string CreateInvite(TripRole role)
    {
        EnsureGuestRole(role);
        InviteToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(InviteTokenLength / 2)).ToLowerInvariant();
        InviteRole = role;
        return InviteToken;
    }

    public void DisableInvite()
    {
        InviteToken = null;
    }

    public TripRole Join(string token, Guid userId)
    {
        if (InviteToken is null || !CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.UTF8.GetBytes(InviteToken),
                System.Text.Encoding.UTF8.GetBytes(token)))
        {
            throw new InviteNotFoundException();
        }

        var existing = _members.FirstOrDefault(member => member.UserId == userId);

        if (existing is null)
        {
            _members.Add(TripMember.Create(userId, InviteRole));
            return InviteRole;
        }

        if (existing.Role == TripRole.Viewer && InviteRole == TripRole.Editor)
        {
            existing.ChangeRole(TripRole.Editor);
        }

        return existing.Role;
    }

    public void ChangeMemberRole(Guid userId, TripRole role)
    {
        EnsureGuestRole(role);
        FindGuest(userId).ChangeRole(role);
    }

    public void RemoveMember(Guid userId)
    {
        _members.Remove(FindGuest(userId));
    }

    private TripMember FindGuest(Guid userId)
    {
        var member = _members.FirstOrDefault(item => item.UserId == userId)
            ?? throw new DomainException("This person is not a member of the trip.", ErrorCodes.MemberNotFound);

        if (member.Role == TripRole.Owner)
        {
            throw new DomainException("The owner cannot be changed or removed.", ErrorCodes.TripOwnerOnly);
        }

        return member;
    }

    private static void EnsureGuestRole(TripRole role)
    {
        if (role is not (TripRole.Editor or TripRole.Viewer))
        {
            throw new DomainException("People can join as editors or viewers.", ErrorCodes.UnknownTripRole);
        }
    }
}
