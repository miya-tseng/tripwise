using TripWise.Domain;

namespace TripWise.UnitTests.Domain;

public class ErrorCodeTests
{
    private static readonly DateOnly FirstDay = new(2021, 5, 1);

    private static TimeSlot Slot(string start, string end) =>
        new(TimeOnly.Parse(start), TimeOnly.Parse(end));

    [Test]
    public void ActivityOverlap_HasCodeAndConflictingActivity()
    {
        var trip = Trip.Create("Tokyo", FirstDay, FirstDay.AddDays(2));
        trip.AddActivity("Senso-ji", FirstDay, Slot("10:00", "11:00"));

        var ex = Assert.Throws<ActivityOverlapException>(() => trip.AddActivity("Ueno Park", FirstDay, Slot("10:30", "11:30")));

        Assert.Multiple(() =>
        {
            Assert.That(ex.Code, Is.EqualTo(ErrorCodes.ActivityOverlap));
            Assert.That(ex.Arguments, Is.EquivalentTo(new Dictionary<string, object>
            {
                ["name"] = "Senso-ji",
                ["start"] = "10:00",
                ["end"] = "11:00",
                ["date"] = "2021-05-01",
            }));
            Assert.That(ex.Message, Is.EqualTo("The activity overlaps with \"Senso-ji\" (10:00-11:00) on 2021-05-01."));
        });
    }

    [Test]
    public void TripDatesConflict_HasCodeAndCount()
    {
        var trip = Trip.Create("Tokyo", FirstDay, FirstDay.AddDays(2));
        trip.AddActivity("Tokyo Tower", FirstDay.AddDays(2), Slot("18:00", "19:00"));
        trip.AddActivity("Shibuya", FirstDay.AddDays(1), Slot("18:00", "19:00"));

        var ex = Assert.Throws<TripDatesConflictException>(() => trip.Reschedule(FirstDay, FirstDay));

        Assert.Multiple(() =>
        {
            Assert.That(ex.Code, Is.EqualTo(ErrorCodes.TripDatesConflict));
            Assert.That(ex.Arguments["count"], Is.EqualTo(2));
        });
    }

    [Test]
    public void TripNameTooLong_HasCodeAndMaxLength()
    {
        var ex = Assert.Throws<DomainException>(() => Trip.Create(new string('a', Trip.MaxNameLength + 1), FirstDay, FirstDay));

        Assert.Multiple(() =>
        {
            Assert.That(ex.Code, Is.EqualTo(ErrorCodes.TripNameTooLong));
            Assert.That(ex.Arguments["maxLength"], Is.EqualTo(Trip.MaxNameLength));
        });
    }

    [Test]
    public void TimeSlotEndBeforeStart_HasCodeWithoutArguments()
    {
        var ex = Assert.Throws<DomainException>(() => Slot("11:00", "10:00"));

        Assert.Multiple(() =>
        {
            Assert.That(ex.Code, Is.EqualTo(ErrorCodes.InvalidTimeSlot));
            Assert.That(ex.Arguments, Is.Empty);
        });
    }

    [Test]
    public void DomainException_WithoutCode_UsesBusinessRuleViolation()
    {
        var ex = new DomainException("Something is wrong.");

        Assert.That(ex.Code, Is.EqualTo(ErrorCodes.BusinessRuleViolation));
    }
}
