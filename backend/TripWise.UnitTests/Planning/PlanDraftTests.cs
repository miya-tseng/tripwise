using TripWise.Application.Dtos;
using TripWise.Application.Planning;
using TripWise.Domain;

namespace TripWise.UnitTests.Planning;

public class PlanDraftTests
{
    private static readonly DateOnly FirstDay = new(2026, 12, 01);

    private static readonly Place SensoJi = new(
        "senso-ji-id", "Senso-ji", "Asakusa, Tokyo", 35.7148, 139.7967, "https://maps.google.com/?cid=1");

    private Trip _trip = null!;
    private Activity _breakfast = null!;

    private static TimeSlot Slot(string start, string end) => new(TimeOnly.Parse(start), TimeOnly.Parse(end));

    [SetUp]
    public void SetUp()
    {
        _trip = Trip.Create("Tokyo", FirstDay, FirstDay.AddDays(2));
        _breakfast = _trip.AddActivity("Breakfast", FirstDay, Slot("08:00", "09:00"));
    }

    [Test]
    public void Add_ProposesANewActivityWithANewRef()
    {
        var draft = new PlanDraft(_trip, []);

        var added = draft.Add("", SensoJi, FirstDay, Slot("09:30", "11:00"), ActivityCategory.Sightseeing, new Money(500, "JPY"));

        Assert.That(added.Ref, Is.EqualTo("new-1"));
        Assert.That(added.Name, Is.EqualTo("Senso-ji"));
        var change = draft.Changes.Single();
        Assert.That(change.Kind, Is.EqualTo(PlanChangeKind.Add));
        Assert.That(change.Place!.PlaceId, Is.EqualTo("senso-ji-id"));
        Assert.That(change.Category, Is.EqualTo(ActivityCategory.Sightseeing));
        Assert.That(change.Cost, Is.EqualTo(500));
        Assert.That(change.Currency, Is.EqualTo("JPY"));
    }

    [Test]
    public void Add_NeverChangesTheRealTrip()
    {
        var draft = new PlanDraft(_trip, []);

        draft.Add("Lunch", null, FirstDay, Slot("12:00", "13:00"), ActivityCategory.Food, Money.Zero);
        draft.Remove(_breakfast.Id.ToString());

        Assert.That(_trip.Activities, Has.Count.EqualTo(1));
        Assert.That(_trip.Activities.Single().Name, Is.EqualTo("Breakfast"));
    }

    [Test]
    public void Add_RejectsAnOverlapAndKeepsTheDraftAsItWas()
    {
        var draft = new PlanDraft(_trip, []);

        var error = Assert.Throws<ActivityOverlapException>(() =>
            draft.Add("Coffee", null, FirstDay, Slot("08:30", "09:30"), ActivityCategory.Food, Money.Zero));

        Assert.That(error!.Message, Does.Contain("Breakfast"));
        Assert.That(draft.Changes, Is.Empty);
    }

    [Test]
    public void Add_RejectsADayOutsideTheTrip()
    {
        var draft = new PlanDraft(_trip, []);

        Assert.Throws<DomainException>(() =>
            draft.Add("Late", null, FirstDay.AddDays(5), Slot("10:00", "11:00"), ActivityCategory.Other, Money.Zero));
    }

    [Test]
    public void Move_ExistingActivity_ProposesAMoveFromItsOriginalTime()
    {
        var draft = new PlanDraft(_trip, []);

        var moved = draft.Move(_breakfast.Id.ToString(), FirstDay.AddDays(1), TimeOnly.Parse("09:00"));

        Assert.That(moved.EndTime, Is.EqualTo(TimeOnly.Parse("10:00")));
        var change = draft.Changes.Single();
        Assert.That(change.Kind, Is.EqualTo(PlanChangeKind.Move));
        Assert.That(change.FromDate, Is.EqualTo(FirstDay));
        Assert.That(change.FromStartTime, Is.EqualTo(TimeOnly.Parse("08:00")));
        Assert.That(change.Date, Is.EqualTo(FirstDay.AddDays(1)));
    }

    [Test]
    public void Move_TwiceKeepsOneChange()
    {
        var draft = new PlanDraft(_trip, []);

        draft.Move(_breakfast.Id.ToString(), FirstDay.AddDays(1), TimeOnly.Parse("09:00"));
        draft.Move(_breakfast.Id.ToString(), FirstDay.AddDays(2), TimeOnly.Parse("10:00"));

        Assert.That(draft.Changes.Single().Date, Is.EqualTo(FirstDay.AddDays(2)));
    }

    [Test]
    public void Move_ProposedActivity_UpdatesTheProposal()
    {
        var draft = new PlanDraft(_trip, []);
        draft.Add("Lunch", null, FirstDay, Slot("12:00", "13:00"), ActivityCategory.Food, Money.Zero);

        draft.Move("new-1", FirstDay, TimeOnly.Parse("12:30"));

        var change = draft.Changes.Single();
        Assert.That(change.Kind, Is.EqualTo(PlanChangeKind.Add));
        Assert.That(change.StartTime, Is.EqualTo(TimeOnly.Parse("12:30")));
        Assert.That(change.EndTime, Is.EqualTo(TimeOnly.Parse("13:30")));
    }

    [Test]
    public void Remove_ProposedActivity_DropsTheProposal()
    {
        var draft = new PlanDraft(_trip, []);
        draft.Add("Lunch", null, FirstDay, Slot("12:00", "13:00"), ActivityCategory.Food, Money.Zero);

        draft.Remove("new-1");

        Assert.That(draft.Changes, Is.Empty);
    }

    [Test]
    public void Remove_ExistingActivity_FreesItsTimeForANewOne()
    {
        var draft = new PlanDraft(_trip, []);

        draft.Remove(_breakfast.Id.ToString());
        draft.Add("Brunch", null, FirstDay, Slot("08:00", "10:00"), ActivityCategory.Food, Money.Zero);

        Assert.That(draft.Changes.Select(change => change.Kind), Is.EqualTo(new[] { PlanChangeKind.Remove, PlanChangeKind.Add }));
    }

    [Test]
    public void UnknownRef_IsRejected()
    {
        var draft = new PlanDraft(_trip, []);

        var error = Assert.Throws<DomainException>(() => draft.Remove("new-9"));

        Assert.That(error!.Message, Does.Contain("new-9"));
    }

    [Test]
    public void PendingChanges_AreReplayedAndNewRefsContinueAfterThem()
    {
        var first = new PlanDraft(_trip, []);
        first.Add("Lunch", null, FirstDay, Slot("12:00", "13:00"), ActivityCategory.Food, Money.Zero);
        first.Add("Dinner", null, FirstDay, Slot("18:00", "19:00"), ActivityCategory.Food, Money.Zero);

        var next = new PlanDraft(_trip, first.Changes);
        var added = next.Add("Tea", null, FirstDay, Slot("15:00", "16:00"), ActivityCategory.Food, Money.Zero);

        Assert.That(added.Ref, Is.EqualTo("new-3"));
        Assert.That(next.Changes, Has.Count.EqualTo(3));
    }

    [Test]
    public void PendingChanges_ThatBreakTheRules_AreRejected()
    {
        var overlapping = new PlanChangeDto
        {
            Kind = PlanChangeKind.Add,
            Ref = "new-1",
            Name = "Coffee",
            Date = FirstDay,
            StartTime = TimeOnly.Parse("08:30"),
            EndTime = TimeOnly.Parse("09:30"),
        };

        Assert.Throws<ActivityOverlapException>(() => new PlanDraft(_trip, [overlapping]));
    }

    [Test]
    public void Snapshot_ListsActivitiesInOrderAndMarksProposals()
    {
        var draft = new PlanDraft(_trip, []);
        draft.Add("Lunch", null, FirstDay, Slot("12:00", "13:00"), ActivityCategory.Food, Money.Zero);

        var snapshot = draft.Snapshot();

        Assert.That(snapshot.Activities.Select(activity => activity.Name), Is.EqualTo(new[] { "Breakfast", "Lunch" }));
        Assert.That(snapshot.Activities.Select(activity => activity.IsProposed), Is.EqualTo(new[] { false, true }));
        Assert.That(snapshot.Activities[0].Ref, Is.EqualTo(_breakfast.Id.ToString()));
    }
}
