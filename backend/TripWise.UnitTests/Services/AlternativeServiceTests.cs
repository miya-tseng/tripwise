using NSubstitute;
using TripWise.Application.Alternatives;
using TripWise.Application.Places;
using TripWise.Application.Services;
using TripWise.Domain;

namespace TripWise.UnitTests.Services;

public class AlternativeServiceTests
{
    private static readonly DateOnly Saturday = new(2021, 05, 01);
    private static readonly Place Daikokuya = Place("daikokuya", "Daikokuya Tempura", 35.7122, 139.7955);

    private ITripRepository _repository = null!;
    private IPlaceSearch _placeSearch = null!;
    private AlternativeService _sut = null!;
    private Trip _trip = null!;
    private Activity _lunch = null!;
    private List<NearbyPlace> _nearby = null!;

    private static Place Place(string id, string name, double latitude = 35.713, double longitude = 139.795) =>
        new(id, name, $"{name} address", latitude, longitude, $"https://maps.google.com/?cid={id}");

    private static TimeSlot Slot(string start, string end) =>
        new(TimeOnly.Parse(start), TimeOnly.Parse(end));

    private static OpeningHours OpenOnSaturday(string opens, string closes) =>
        new([new OpeningPeriod(
            new WeeklyTime(DayOfWeek.Saturday, TimeOnly.Parse(opens)),
            new WeeklyTime(DayOfWeek.Saturday, TimeOnly.Parse(closes)))]);

    private static NearbyPlace Nearby(string name, OpeningHours? hours = null) =>
        new(Place(name.ToLowerInvariant().Replace(' ', '-'), name), 4.2, 100, hours);

    [SetUp]
    public void SetUp()
    {
        _repository = Substitute.For<ITripRepository>();
        _placeSearch = Substitute.For<IPlaceSearch>();
        _sut = new AlternativeService(_repository, _placeSearch);

        _trip = Trip.Create("Tokyo", Saturday, Saturday.AddDays(2));
        _lunch = _trip.AddActivity(
            "",
            Saturday,
            Slot("12:00", "13:00"),
            place: Daikokuya,
            details: new ActivityDetails(ActivityCategory.Food));
        _repository.GetByIdAsync(_trip.Id, Arg.Any<CancellationToken>()).Returns(_trip);

        _nearby = [];
        _placeSearch.SearchNearbyAsync(Arg.Any<NearbySearch>(), Arg.Any<CancellationToken>()).Returns(_ => _nearby);
    }

    [Test]
    public void FindAsync_WithUnknownTrip_ThrowsNotFound()
    {
        Assert.ThrowsAsync<TripNotFoundException>(() => _sut.FindAsync(Guid.NewGuid(), _lunch.Id, AlternativeReason.Closed));
    }

    [Test]
    public void FindAsync_WithUnknownActivity_ThrowsNotFound()
    {
        Assert.ThrowsAsync<ActivityNotFoundException>(() => _sut.FindAsync(_trip.Id, Guid.NewGuid(), AlternativeReason.Closed));
    }

    [Test]
    public void FindAsync_ForActivityThatCannotBeFoundInATripWithoutPlaces_ThrowsDomainException()
    {
        var trip = Trip.Create("Hong Kong", Saturday, Saturday.AddDays(1));
        var freeTime = trip.AddActivity("Free time", Saturday, Slot("15:00", "16:00"));
        _repository.GetByIdAsync(trip.Id, Arg.Any<CancellationToken>()).Returns(trip);

        var ex = Assert.ThrowsAsync<DomainException>(() => _sut.FindAsync(trip.Id, freeTime.Id, AlternativeReason.Other));

        Assert.That(ex!.Message, Is.EqualTo("Could not find where \"Free time\" is. Edit the activity and choose its place."));
    }

    [Test]
    public async Task FindAsync_ForActivityWithoutPlaceAndNoStopBefore_SearchesItsNameFirst()
    {
        var trip = Trip.Create("香港四天", Saturday, Saturday.AddDays(1));
        var dinner = trip.AddActivity("晚餐：麥奀雲吞麵世家", Saturday, Slot("19:00", "20:30"));
        _repository.GetByIdAsync(trip.Id, Arg.Any<CancellationToken>()).Returns(trip);
        var found = new Place("mak-id", "麥奀雲吞麵世家", "Central, Hong Kong", 22.28, 114.15, "https://maps.google.com/?cid=9");
        _placeSearch.FindAsync("麥奀雲吞麵世家, 香港四天", Arg.Any<GeoPoint?>(), Arg.Any<CancellationToken>()).Returns(found);
        _placeSearch.SearchNearbyAsync(Arg.Any<NearbySearch>(), Arg.Any<CancellationToken>()).Returns([]);

        await _sut.FindAsync(trip.Id, dinner.Id, AlternativeReason.Closed);

        await _placeSearch.Received(1).SearchNearbyAsync(
            Arg.Is<NearbySearch>(search => search.Center == new GeoPoint(22.28, 114.15)),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task FindAsync_StartsFromTheStopBeforeIt()
    {
        var trip = Trip.Create("香港四天", Saturday, Saturday.AddDays(1));
        trip.AddActivity("抵達香港機場", Saturday, Slot("09:30", "11:30"));
        var lunch = trip.AddActivity("午餐：添好運", Saturday, Slot("12:00", "13:30"));
        _repository.GetByIdAsync(trip.Id, Arg.Any<CancellationToken>()).Returns(trip);
        var airport = new Place("hkg", "香港國際機場", "Chek Lap Kok, Hong Kong", 22.308, 113.918, "https://maps.google.com/?cid=1");
        _placeSearch.FindAsync("抵達香港機場, 香港四天", Arg.Any<GeoPoint?>(), Arg.Any<CancellationToken>()).Returns(airport);
        _placeSearch.SearchNearbyAsync(Arg.Any<NearbySearch>(), Arg.Any<CancellationToken>()).Returns([]);

        await _sut.FindAsync(trip.Id, lunch.Id, AlternativeReason.Closed);

        await _placeSearch.Received(1).SearchNearbyAsync(
            Arg.Is<NearbySearch>(search => search.Center == new GeoPoint(22.308, 113.918)),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task CenterAsync_ForActivityThatCannotBeFound_UsesThePreviousPlaceOfTheDay()
    {
        var later = _trip.AddActivity("Free time", Saturday, Slot("15:00", "16:00"));

        var center = await _sut.CenterAsync(_trip.Id, later.Id);

        Assert.That(center, Is.EqualTo(new GeoPoint(_lunch.Place!.Latitude, _lunch.Place.Longitude)));
    }

    [TestCase("麥當勞 (機場中央客運廊(禁區))", false)]
    [TestCase("Plaza Premium Lounge (Near Gate 35)", false)]
    [TestCase("美國運通百夫長卡貴賓室", false)]
    [TestCase("星巴克 (香港國際機場店)", true)]
    public void IsOpenToEveryone_LeavesOutPlacesTravellersCannotEnter(string name, bool open)
    {
        var place = new Place("id", name, "Airport", 22.3, 113.9, "https://maps.google.com/?cid=1");

        Assert.That(AlternativeService.IsOpenToEveryone(place), Is.EqualTo(open));
    }

    [TestCase("晚餐：麥奀雲吞麵世家", "麥奀雲吞麵世家")]
    [TestCase("Lunch: Tim Ho Wan", "Tim Ho Wan")]
    [TestCase("太平山頂", "太平山頂")]
    public void SearchTextOf_DropsTheMealPrefix(string name, string text)
    {
        Assert.That(AlternativeService.SearchTextOf(name), Is.EqualTo(text));
    }

    [Test]
    public void FindAsync_WithUnknownReason_ThrowsDomainException()
    {
        Assert.ThrowsAsync<DomainException>(() => _sut.FindAsync(_trip.Id, _lunch.Id, (AlternativeReason)42));
    }

    [Test]
    public async Task FindAsync_SearchesAroundTheOriginalPlaceForTheSameKind()
    {
        await _sut.FindAsync(_trip.Id, _lunch.Id, AlternativeReason.Closed);

        await _placeSearch.Received(1).SearchNearbyAsync(
            Arg.Is<NearbySearch>(search =>
                search.Center == new GeoPoint(Daikokuya.Latitude, Daikokuya.Longitude)
                && search.RadiusMeters == AlternativeService.SearchRadiusMeters
                && search.MaxResults == AlternativeService.CandidatesToRank
                && search.IncludedTypes.Contains("restaurant")
                && search.ExcludedPrimaryTypes.Count == 0),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task FindAsync_WhenRaining_SearchesIndoorPlacesOnly()
    {
        var walk = _trip.AddActivity(
            "",
            Saturday,
            Slot("15:00", "16:00"),
            place: Place("ueno-park", "Ueno Park"),
            details: new ActivityDetails(ActivityCategory.Sightseeing));

        await _sut.FindAsync(_trip.Id, walk.Id, AlternativeReason.Raining);

        await _placeSearch.Received(1).SearchNearbyAsync(
            Arg.Is<NearbySearch>(search =>
                search.IncludedTypes.Contains("museum")
                && !search.IncludedTypes.Contains("park")
                && search.ExcludedPrimaryTypes.Contains("park")),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task FindAsync_LeavesOutTheOriginalPlaceAndPlacesAlreadyInTheTrip()
    {
        var dinner = Place("imahan", "Asakusa Imahan");
        _trip.AddActivity("", Saturday.AddDays(1), Slot("18:00", "19:00"), place: dinner);
        _nearby =
        [
            new NearbyPlace(Daikokuya),
            new NearbyPlace(dinner),
            Nearby("Yoroiya"),
            Nearby("Yoroiya"),
        ];

        var alternatives = await _sut.FindAsync(_trip.Id, _lunch.Id, AlternativeReason.Other);

        Assert.That(alternatives.Select(alternative => alternative.Place.Name), Is.EqualTo(new[] { "Yoroiya" }));
    }

    [Test]
    public async Task FindAsync_PutsPlacesOpenAtTheActivityTimeFirst()
    {
        _nearby =
        [
            Nearby("Izakaya", OpenOnSaturday("17:00", "23:00")),
            Nearby("Unknown hours"),
            Nearby("Ramen", OpenOnSaturday("11:00", "20:00")),
            Nearby("Closes at half past twelve", OpenOnSaturday("11:00", "12:30")),
            Nearby("Cafe", OpenOnSaturday("10:00", "18:00")),
        ];

        var alternatives = await _sut.FindAsync(_trip.Id, _lunch.Id, AlternativeReason.Other);

        Assert.Multiple(() =>
        {
            Assert.That(
                alternatives.Select(alternative => alternative.Place.Name),
                Is.EqualTo(new[] { "Ramen", "Cafe", "Unknown hours", "Izakaya", "Closes at half past twelve" }));
            Assert.That(
                alternatives.Select(alternative => alternative.OpenAtActivityTime),
                Is.EqualTo(new bool?[] { true, true, null, false, false }));
        });
    }

    [Test]
    public async Task FindAsync_WhenClosed_LeavesOutPlacesKnownToBeClosedThen()
    {
        _nearby =
        [
            Nearby("Izakaya", OpenOnSaturday("17:00", "23:00")),
            Nearby("Unknown hours"),
            Nearby("Ramen", OpenOnSaturday("11:00", "20:00")),
        ];

        var alternatives = await _sut.FindAsync(_trip.Id, _lunch.Id, AlternativeReason.Closed);

        Assert.That(alternatives.Select(alternative => alternative.Place.Name), Is.EqualTo(new[] { "Ramen", "Unknown hours" }));
    }

    [Test]
    public async Task FindAsync_ReturnsAtMostFiveAlternatives()
    {
        _nearby = Enumerable.Range(1, 12).Select(number => Nearby($"Restaurant {number}")).ToList();

        var alternatives = await _sut.FindAsync(_trip.Id, _lunch.Id, AlternativeReason.Other);

        Assert.That(
            alternatives.Select(alternative => alternative.Place.Name),
            Is.EqualTo(Enumerable.Range(1, AlternativeService.MaxAlternatives).Select(number => $"Restaurant {number}")));
    }

    [Test]
    public async Task FindAsync_ReturnsTheDistanceFromTheOriginalPlaceAndTheRating()
    {
        _nearby = [new NearbyPlace(Place("near", "Near", 35.7122, 139.7966), 4.4, 321)];

        var alternative = (await _sut.FindAsync(_trip.Id, _lunch.Id, AlternativeReason.Other)).Single();

        Assert.Multiple(() =>
        {
            Assert.That(alternative.DistanceMeters, Is.InRange(95, 105));
            Assert.That(alternative.Rating, Is.EqualTo(4.4));
            Assert.That(alternative.RatingCount, Is.EqualTo(321));
            Assert.That(alternative.Place.GoogleMapsUri, Is.EqualTo("https://maps.google.com/?cid=near"));
        });
    }

    [Test]
    public async Task FindAsync_DoesNotChangeTheTrip()
    {
        _nearby = [Nearby("Ramen")];

        await _sut.FindAsync(_trip.Id, _lunch.Id, AlternativeReason.Closed);

        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
        Assert.That(_lunch.Place, Is.EqualTo(Daikokuya));
    }
}
