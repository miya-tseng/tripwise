using NSubstitute;
using TripWise.Application.Places;
using TripWise.Application.Services;
using TripWise.Domain;

namespace TripWise.UnitTests.Services;

public class PlaceLinkServiceTests
{
    private static readonly DateOnly FirstDay = new(2027, 1, 1);
    private static readonly Place Airport = new("hkg", "香港國際機場", "Chek Lap Kok, Hong Kong", 22.308, 113.918, "https://maps.google.com/?cid=1");
    private static readonly Place TimHoWan = new("thw", "添好運", "Central, Hong Kong", 22.285, 114.158, "https://maps.google.com/?cid=2");
    private static readonly Place TaipeiBranch = new("thw-tpe", "添好運 台北站前店", "Taipei", 25.046, 121.517, "https://maps.google.com/?cid=3");

    private ITripRepository _repository = null!;
    private IPlaceSearch _placeSearch = null!;
    private PlaceLinkService _sut = null!;
    private Trip _trip = null!;

    private static TimeSlot Slot(int start, int end) => new(new TimeOnly(start, 0), new TimeOnly(end, 0));

    [SetUp]
    public void SetUp()
    {
        _repository = Substitute.For<ITripRepository>();
        _placeSearch = Substitute.For<IPlaceSearch>();
        _trip = Trip.Create("香港四天", FirstDay, FirstDay.AddDays(3));
        _repository.GetByIdAsync(_trip.Id, Arg.Any<CancellationToken>()).Returns(_trip);
        _sut = new PlaceLinkService(_repository, _placeSearch);
    }

    private Activity Add(string name, int start, ActivityCategory category = ActivityCategory.Sightseeing) =>
        _trip.AddActivity(name, FirstDay, Slot(start, start + 1), Money.Zero, null, new ActivityDetails(category));

    [Test]
    public async Task LinkMissingAsync_FindsEachPlaceNearTheStopBeforeIt()
    {
        var arrival = Add("抵達香港機場", 9);
        var lunch = Add("午餐：添好運", 12, ActivityCategory.Food);
        _placeSearch.FindAsync("抵達香港機場, 香港四天", null, Arg.Any<CancellationToken>()).Returns(Airport);
        _placeSearch.FindAsync("添好運, 香港四天", new GeoPoint(Airport.Latitude, Airport.Longitude), Arg.Any<CancellationToken>())
            .Returns(TimHoWan);

        var result = await _sut.LinkMissingAsync(_trip.Id);

        Assert.Multiple(() =>
        {
            Assert.That(arrival.Place, Is.EqualTo(Airport));
            Assert.That(lunch.Place, Is.EqualTo(TimHoWan));
            Assert.That(lunch.Name, Is.EqualTo("午餐：添好運"));
            Assert.That(result.Linked.Select(item => item.Place.Name), Is.EqualTo(new[] { "香港國際機場", "添好運" }));
            Assert.That(result.NotFound, Is.Empty);
        });
        await _repository.Received(1).UpdateAsync(_trip, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task LinkMissingAsync_IgnoresAPlaceFarFromTheTrip()
    {
        Add("抵達香港機場", 9);
        var lunch = Add("午餐：添好運", 12, ActivityCategory.Food);
        _placeSearch.FindAsync("抵達香港機場, 香港四天", Arg.Any<GeoPoint?>(), Arg.Any<CancellationToken>()).Returns(Airport);
        _placeSearch.FindAsync("添好運, 香港四天", Arg.Any<GeoPoint?>(), Arg.Any<CancellationToken>()).Returns(TaipeiBranch);

        var result = await _sut.LinkMissingAsync(_trip.Id);

        Assert.That(lunch.Place, Is.Null);
        Assert.That(result.NotFound, Is.EqualTo(new[] { "午餐：添好運" }));
    }

    [Test]
    public async Task LinkMissingAsync_LeavesOtherActivitiesAndExistingPlacesAlone()
    {
        Add("Free time", 15, ActivityCategory.Other);
        _trip.AddActivity("Peak", FirstDay, Slot(17, 18), Money.Zero, TimHoWan, new ActivityDetails(ActivityCategory.Sightseeing));

        var result = await _sut.LinkMissingAsync(_trip.Id);

        Assert.That(result.Linked, Is.Empty);
        await _placeSearch.DidNotReceiveWithAnyArgs().FindAsync(default!, default, default);
        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Test]
    public async Task LinkMissingAsync_ReportsActivitiesThatCannotBeFound()
    {
        Add("Secret garden", 9);

        var result = await _sut.LinkMissingAsync(_trip.Id);

        Assert.That(result.NotFound, Is.EqualTo(new[] { "Secret garden" }));
        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Test]
    public async Task LinkMissingAsync_TriesTheNameAloneNearTheStopBefore()
    {
        Add("抵達香港機場", 9);
        var peak = Add("太平山頂", 14);
        var thePeak = new Place("peak", "太平山頂", "The Peak, Hong Kong", 22.271, 114.150, "https://maps.google.com/?cid=4");
        _placeSearch.FindAsync("抵達香港機場, 香港四天", Arg.Any<GeoPoint?>(), Arg.Any<CancellationToken>()).Returns(Airport);
        _placeSearch.FindAsync("太平山頂", new GeoPoint(Airport.Latitude, Airport.Longitude), Arg.Any<CancellationToken>())
            .Returns(thePeak);

        await _sut.LinkMissingAsync(_trip.Id);

        Assert.That(peak.Place, Is.EqualTo(thePeak));
    }

    [Test]
    public async Task LinkMissingAsync_PrefersTheBranchNearestTheStopBefore()
    {
        Add("抵達香港機場", 9);
        var lunch = Add("午餐：添好運", 12, ActivityCategory.Food);
        var tungChung = new Place("thw-tc", "添好運點心專門店", "Tung Chung, Hong Kong", 22.289, 113.941, "https://maps.google.com/?cid=5");
        _placeSearch.FindAsync("抵達香港機場, 香港四天", Arg.Any<GeoPoint?>(), Arg.Any<CancellationToken>()).Returns(Airport);
        _placeSearch.FindNearestAsync("添好運", new GeoPoint(Airport.Latitude, Airport.Longitude), Arg.Any<CancellationToken>())
            .Returns(tungChung);
        _placeSearch.FindAsync("添好運, 香港四天", Arg.Any<GeoPoint?>(), Arg.Any<CancellationToken>()).Returns(TimHoWan);

        await _sut.LinkMissingAsync(_trip.Id);

        Assert.That(lunch.Place, Is.EqualTo(tungChung));
    }

    [Test]
    public async Task LinkMissingAsync_LooksForTheBestKnownSightNotTheNearest()
    {
        Add("抵達香港機場", 9);
        var peak = Add("太平山頂", 14);
        var thePeak = new Place("peak", "太平山", "The Peak, Hong Kong", 22.271, 114.150, "https://maps.google.com/?cid=4");
        _placeSearch.FindAsync("抵達香港機場, 香港四天", Arg.Any<GeoPoint?>(), Arg.Any<CancellationToken>()).Returns(Airport);
        _placeSearch.FindAsync("太平山頂, 香港四天", Arg.Any<GeoPoint?>(), Arg.Any<CancellationToken>()).Returns(thePeak);

        await _sut.LinkMissingAsync(_trip.Id);

        Assert.That(peak.Place, Is.EqualTo(thePeak));
        await _placeSearch.DidNotReceive().FindNearestAsync("太平山頂", Arg.Any<GeoPoint>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public void LinkActivityPlace_WhenTheActivityHasAPlace_Throws()
    {
        var peak = _trip.AddActivity("Peak", FirstDay, Slot(17, 18), Money.Zero, TimHoWan);

        Assert.Throws<DomainException>(() => _trip.LinkActivityPlace(peak.Id, Airport));
    }
}
