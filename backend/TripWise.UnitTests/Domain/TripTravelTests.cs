using TripWise.Domain;

namespace TripWise.UnitTests.Domain;

public class TripTravelTests
{
    private static readonly DateOnly FirstDay = new(2026, 12, 1);

    private static Place PlaceAt(string id) => new(id, id, $"{id} address", 35.7, 139.8, $"https://maps.google.com/?cid={id}");

    private static TimeSlot Slot(int startHour, int endHour) => new(new TimeOnly(startHour, 0), new TimeOnly(endHour, 0));

    private Trip _trip = null!;

    [SetUp]
    public void SetUp()
    {
        _trip = Trip.Create("Tokyo", FirstDay, FirstDay.AddDays(1));
    }

    private Activity Add(string name, int day, int startHour, bool withPlace = true) =>
        _trip.AddActivity(
            name,
            FirstDay.AddDays(day),
            Slot(startHour, startHour + 1),
            Money.Zero,
            withPlace ? PlaceAt(name) : null,
            ActivityDetails.Default);

    [Test]
    public void ConsecutivePlaces_PairsPlacesInTimeOrderOnEachDay()
    {
        var lunch = Add("Lunch", 0, 12);
        var temple = Add("Temple", 0, 9);
        Add("Free time", 0, 14, withPlace: false);
        var tower = Add("Tower", 0, 16);
        Add("Park", 1, 9);

        var pairs = _trip.ConsecutivePlaces().Select(pair => (pair.From.Name, pair.To.Name));

        Assert.That(pairs, Is.EqualTo(new[] { (temple.Name, lunch.Name), (lunch.Name, tower.Name) }));
    }

    [Test]
    public void SetArrivalMode_ChangesAndClearsTheWayToGetThere()
    {
        var temple = Add("Temple", 0, 9);

        _trip.SetArrivalMode(temple.Id, TravelMode.Walk);
        Assert.That(temple.ArrivalMode, Is.EqualTo(TravelMode.Walk));

        _trip.SetArrivalMode(temple.Id, null);
        Assert.That(temple.ArrivalMode, Is.Null);
    }

    [Test]
    public void SetArrivalMode_ForAnUnknownActivity_Throws()
    {
        Assert.Throws<ActivityNotFoundException>(() => _trip.SetArrivalMode(Guid.NewGuid(), TravelMode.Walk));
    }

    [Test]
    public void SetArrivalMode_WithAnUnknownMode_Throws()
    {
        var temple = Add("Temple", 0, 9);

        Assert.Throws<DomainException>(() => _trip.SetArrivalMode(temple.Id, (TravelMode)42));
    }
}
