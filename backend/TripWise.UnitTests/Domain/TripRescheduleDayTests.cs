using TripWise.Domain;

namespace TripWise.UnitTests.Domain;

public class TripRescheduleDayTests
{
    private static readonly DateOnly FirstDay = new(2026, 12, 1);

    private static Place PlaceAt(string id) => new(id, id, $"{id} address", 35.7, 139.8, $"https://maps.google.com/?cid={id}");

    private Trip _trip = null!;

    [SetUp]
    public void SetUp()
    {
        _trip = Trip.Create("Tokyo", FirstDay, FirstDay.AddDays(1));
    }

    private Activity Add(string name, int startHour, BookingStatus booking = BookingStatus.NotNeeded, bool withPlace = true) =>
        _trip.AddActivity(
            name,
            FirstDay,
            new TimeSlot(new TimeOnly(startHour, 0), new TimeOnly(startHour + 1, 0)),
            Money.Zero,
            withPlace ? PlaceAt(name) : null,
            new ActivityDetails(bookingStatus: booking));

    [Test]
    public void RescheduleDay_SwapsActivitiesThatWouldOverlapOneByOne()
    {
        var temple = Add("Temple", 9);
        var tower = Add("Tower", 10);

        _trip.RescheduleDay(FirstDay, new Dictionary<Guid, TimeOnly>
        {
            [temple.Id] = new(10, 0),
            [tower.Id] = new(9, 0),
        });

        Assert.That(temple.TimeSlot.Start, Is.EqualTo(new TimeOnly(10, 0)));
        Assert.That(tower.TimeSlot.Start, Is.EqualTo(new TimeOnly(9, 0)));
        Assert.That(temple.TimeSlot.Duration, Is.EqualTo(TimeSpan.FromHours(1)));
    }

    [Test]
    public void RescheduleDay_ThatOverlaps_ChangesNothing()
    {
        var temple = Add("Temple", 9);
        var tower = Add("Tower", 11);
        var lunch = Add("Lunch", 12, withPlace: false);

        Assert.Throws<ActivityOverlapException>(() => _trip.RescheduleDay(FirstDay, new Dictionary<Guid, TimeOnly>
        {
            [temple.Id] = new(11, 0),
            [tower.Id] = new(12, 30),
        }));

        Assert.That(temple.TimeSlot.Start, Is.EqualTo(new TimeOnly(9, 0)));
        Assert.That(tower.TimeSlot.Start, Is.EqualTo(new TimeOnly(11, 0)));
        Assert.That(lunch.TimeSlot.Start, Is.EqualTo(new TimeOnly(12, 0)));
    }

    [Test]
    public void RescheduleDay_WithAnActivityOfAnotherDay_Throws()
    {
        var temple = Add("Temple", 9);

        Assert.Throws<DomainException>(() => _trip.RescheduleDay(FirstDay.AddDays(1), new Dictionary<Guid, TimeOnly>
        {
            [temple.Id] = new(10, 0),
        }));
    }

    [Test]
    public void RescheduleDay_OutsideTheTrip_Throws()
    {
        Assert.Throws<DomainException>(() => _trip.RescheduleDay(FirstDay.AddDays(5), new Dictionary<Guid, TimeOnly>()));
    }

    [TestCase(BookingStatus.NotNeeded, true, false)]
    [TestCase(BookingStatus.ToBook, true, false)]
    [TestCase(BookingStatus.Booked, true, true)]
    [TestCase(BookingStatus.Paid, true, true)]
    [TestCase(BookingStatus.NotNeeded, false, true)]
    public void IsFixedInRoute_KeepsBookedActivitiesAndActivitiesWithoutAPlace(BookingStatus booking, bool withPlace, bool isFixed)
    {
        var activity = Add("Temple", 9, booking, withPlace);

        Assert.That(Trip.IsFixedInRoute(activity), Is.EqualTo(isFixed));
    }
}
