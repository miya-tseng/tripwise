using TripWise.Domain;

namespace TripWise.UnitTests.Domain;

public class TripReplaceActivityPlaceTests
{
    private static readonly DateOnly FirstDay = new(2021, 05, 01);

    private static readonly Place Daikokuya = Place("daikokuya-id", "Daikokuya Tempura");
    private static readonly Place Yoroiya = Place("yoroiya-id", "Asakusa Yoroiya Ramen");

    private Trip _trip = null!;

    private static Place Place(string id, string name) =>
        new(id, name, $"{name} address", 35.71, 139.79, $"https://maps.google.com/?cid={id}");

    private static TimeSlot Slot(string start, string end) =>
        new(TimeOnly.Parse(start), TimeOnly.Parse(end));

    [SetUp]
    public void CreateTrip()
    {
        _trip = Trip.Create("Tokyo", FirstDay, FirstDay.AddDays(2));
    }

    [Test]
    public void ReplaceActivityPlace_ChangesThePlaceAndTheName()
    {
        var lunch = _trip.AddActivity("Lunch", FirstDay, Slot("12:00", "13:00"), place: Daikokuya);

        var replaced = _trip.ReplaceActivityPlace(lunch.Id, Yoroiya);

        Assert.Multiple(() =>
        {
            Assert.That(replaced, Is.SameAs(lunch));
            Assert.That(replaced.Place, Is.EqualTo(Yoroiya));
            Assert.That(replaced.Name, Is.EqualTo("Asakusa Yoroiya Ramen"));
        });
    }

    [Test]
    public void ReplaceActivityPlace_KeepsTheDayTimeCostAndNotesButNotTheOldBooking()
    {
        var details = new ActivityDetails(ActivityCategory.Food, BookingStatus.Booked, "Counter seats", "ABC123", "https://example.com/booking");
        var lunch = _trip.AddActivity("Lunch", FirstDay.AddDays(1), Slot("12:00", "13:00"), new Money(3000, "JPY"), Daikokuya, details);

        _trip.ReplaceActivityPlace(lunch.Id, Yoroiya);

        Assert.Multiple(() =>
        {
            Assert.That(lunch.Date, Is.EqualTo(FirstDay.AddDays(1)));
            Assert.That(lunch.TimeSlot, Is.EqualTo(Slot("12:00", "13:00")));
            Assert.That(lunch.Cost, Is.EqualTo(new Money(3000, "JPY")));
            Assert.That(lunch.Details.Category, Is.EqualTo(ActivityCategory.Food));
            Assert.That(lunch.Details.Notes, Is.EqualTo("Counter seats"));
            Assert.That(lunch.Details.BookingStatus, Is.EqualTo(BookingStatus.ToBook));
            Assert.That(lunch.Details.ConfirmationCode, Is.Empty);
            Assert.That(lunch.Details.Link, Is.Null);
        });
    }

    [TestCase(BookingStatus.NotNeeded, BookingStatus.NotNeeded)]
    [TestCase(BookingStatus.ToBook, BookingStatus.ToBook)]
    [TestCase(BookingStatus.Paid, BookingStatus.ToBook)]
    public void ReplaceActivityPlace_AsksToBookTheNewPlaceWhenTheOldOneWasBooked(BookingStatus before, BookingStatus after)
    {
        var lunch = _trip.AddActivity("Lunch", FirstDay, Slot("12:00", "13:00"), place: Daikokuya, details: new ActivityDetails(ActivityCategory.Food, before));

        _trip.ReplaceActivityPlace(lunch.Id, Yoroiya);

        Assert.That(lunch.Details.BookingStatus, Is.EqualTo(after));
    }

    [Test]
    public void ReplaceActivityPlace_WithALongPlaceName_ShortensTheActivityName()
    {
        var lunch = _trip.AddActivity("Lunch", FirstDay, Slot("12:00", "13:00"), place: Daikokuya);

        _trip.ReplaceActivityPlace(lunch.Id, Place("long-id", new string('a', Activity.MaxNameLength + 20)));

        Assert.That(lunch.Name, Has.Length.EqualTo(Activity.MaxNameLength));
    }

    [Test]
    public void ReplaceActivityPlace_ForUnknownActivity_ThrowsNotFound()
    {
        Assert.Throws<ActivityNotFoundException>(() => _trip.ReplaceActivityPlace(Guid.NewGuid(), Yoroiya));
    }
}
