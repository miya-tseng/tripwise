using TripWise.Domain;

namespace TripWise.UnitTests.Domain;

public class TripSharingTests
{
    private static readonly DateOnly FirstDay = new(2026, 12, 1);
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Friend = Guid.NewGuid();

    private Trip _trip = null!;

    [SetUp]
    public void SetUp()
    {
        _trip = Trip.Create("Tokyo", FirstDay, FirstDay.AddDays(2));
        _trip.MakeOwner(Owner);
    }

    [Test]
    public void MakeOwner_GivesTheTripItsOwner()
    {
        Assert.That(_trip.RoleOf(Owner), Is.EqualTo(TripRole.Owner));
        Assert.That(_trip.RoleOf(Friend), Is.Null);
        Assert.Throws<DomainException>(() => _trip.MakeOwner(Friend));
    }

    [TestCase(TripRole.Editor)]
    [TestCase(TripRole.Viewer)]
    public void Join_WithTheInviteToken_AddsTheFriendWithTheInviteRole(TripRole role)
    {
        var token = _trip.CreateInvite(role);

        var joined = _trip.Join(token, Friend);

        Assert.That(joined, Is.EqualTo(role));
        Assert.That(_trip.RoleOf(Friend), Is.EqualTo(role));
        Assert.That(token, Has.Length.EqualTo(Trip.InviteTokenLength));
    }

    [Test]
    public void CreateInvite_ReplacesTheOldLink()
    {
        var old = _trip.CreateInvite(TripRole.Viewer);
        _trip.CreateInvite(TripRole.Editor);

        Assert.Throws<InviteNotFoundException>(() => _trip.Join(old, Friend));
    }

    [Test]
    public void Join_AfterTheLinkIsTurnedOff_Throws()
    {
        var token = _trip.CreateInvite(TripRole.Viewer);
        _trip.DisableInvite();

        Assert.Throws<InviteNotFoundException>(() => _trip.Join(token, Friend));
    }

    [Test]
    public void Join_AnEditorLinkPromotesAViewerButNeverDemotes()
    {
        _trip.Join(_trip.CreateInvite(TripRole.Viewer), Friend);
        _trip.Join(_trip.CreateInvite(TripRole.Editor), Friend);
        Assert.That(_trip.RoleOf(Friend), Is.EqualTo(TripRole.Editor));

        _trip.Join(_trip.CreateInvite(TripRole.Viewer), Friend);
        Assert.That(_trip.RoleOf(Friend), Is.EqualTo(TripRole.Editor));

        _trip.Join(_trip.CreateInvite(TripRole.Viewer), Owner);
        Assert.That(_trip.RoleOf(Owner), Is.EqualTo(TripRole.Owner));
    }

    [Test]
    public void CreateInvite_ForOwners_Throws()
    {
        Assert.Throws<DomainException>(() => _trip.CreateInvite(TripRole.Owner));
    }

    [Test]
    public void ChangeMemberRole_AndRemoveMember_WorkOnGuestsOnly()
    {
        _trip.Join(_trip.CreateInvite(TripRole.Viewer), Friend);

        _trip.ChangeMemberRole(Friend, TripRole.Editor);
        Assert.That(_trip.RoleOf(Friend), Is.EqualTo(TripRole.Editor));

        _trip.RemoveMember(Friend);
        Assert.That(_trip.RoleOf(Friend), Is.Null);

        Assert.Throws<DomainException>(() => _trip.RemoveMember(Owner));
        Assert.Throws<DomainException>(() => _trip.ChangeMemberRole(Owner, TripRole.Viewer));
        Assert.Throws<DomainException>(() => _trip.RemoveMember(Guid.NewGuid()));
    }
}
