using NSubstitute;
using TripWise.Application.Dtos;
using TripWise.Application.Places;
using TripWise.Application.Travel;
using TripWise.Domain;

namespace TripWise.UnitTests.Travel;

public class BestRouteServiceTests
{
    private static readonly DateOnly FirstDay = new(2026, 12, 1);

    private ITripRepository _repository = null!;
    private IRouteProvider _routes = null!;
    private BestRouteService _sut = null!;
    private Trip _trip = null!;

    private static Place PlaceAt(string name, double kilometersEast) =>
        new(name, name, $"{name} address", 0, kilometersEast / 111.32, $"https://maps.google.com/?cid={name}");

    [SetUp]
    public void SetUp()
    {
        _repository = Substitute.For<ITripRepository>();
        _routes = Substitute.For<IRouteProvider>();
        _routes.GetLegAsync(Arg.Any<GeoPoint>(), Arg.Any<GeoPoint>(), Arg.Any<TravelMode>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var meters = RouteOrder.Meters(call.ArgAt<GeoPoint>(0), call.ArgAt<GeoPoint>(1));
                return new TravelLeg(call.ArgAt<TravelMode>(2), (int)meters, TimeSpan.FromMinutes(meters / 250));
            });
        _trip = Trip.Create("Line", FirstDay, FirstDay.AddDays(1));
        _repository.GetByIdAsync(_trip.Id, Arg.Any<CancellationToken>()).Returns(_trip);
        _sut = new BestRouteService(_repository, _routes);
    }

    private Activity Add(string name, double kilometersEast, int startHour, int endHour, BookingStatus booking = BookingStatus.NotNeeded) =>
        _trip.AddActivity(
            name,
            FirstDay,
            new TimeSlot(new TimeOnly(startHour, 0), new TimeOnly(endHour, 0)),
            Money.Zero,
            PlaceAt(name, kilometersEast),
            new ActivityDetails(bookingStatus: booking));

    private static string Describe(BestRouteDto route) =>
        string.Join(", ", route.Activities.Select(activity => $"{activity.Name} {activity.StartTime:HH\\:mm}-{activity.EndTime:HH\\:mm}"));

    [Test]
    public async Task ProposeAsync_ReordersTheDayAndPlacesActivitiesBackToBack()
    {
        Add("A", 0, 9, 10);
        Add("C", 10, 10, 11);
        Add("B", 5, 12, 13);

        var route = await _sut.ProposeAsync(_trip.Id, FirstDay);

        Assert.That(route.Outcome, Is.EqualTo(BestRouteOutcome.Shorter));
        Assert.That(Describe(route), Is.EqualTo("A 09:00-10:00, B 10:20-11:20, C 11:40-12:40"));
        Assert.That(route.CurrentTravelMinutes, Is.EqualTo(60));
        Assert.That(route.ProposedTravelMinutes, Is.EqualTo(40));
        Assert.That(route.SavedMinutes, Is.EqualTo(20));
    }

    [Test]
    public async Task ProposeAsync_NeverMovesBookedActivities()
    {
        Add("A", 0, 9, 10);
        Add("C", 10, 10, 11);
        Add("Show", 5, 11, 12, BookingStatus.Booked);
        Add("B", 4, 13, 14);

        var route = await _sut.ProposeAsync(_trip.Id, FirstDay);

        var show = route.Activities.Single(activity => activity.Name == "Show");
        Assert.That(show.StartTime, Is.EqualTo(new TimeOnly(11, 0)));
        Assert.That(show.Fixed, Is.True);
        Assert.That(show.Moved, Is.False);
        Assert.That(route.Activities.Where(activity => activity.Name != "Show").All(activity =>
            activity.EndTime <= show.StartTime || activity.StartTime >= show.EndTime), Is.True);
    }

    [Test]
    public async Task ProposeAsync_DoesNotSaveAnything()
    {
        Add("A", 0, 9, 10);
        Add("C", 10, 10, 11);
        Add("B", 5, 12, 13);

        await _sut.ProposeAsync(_trip.Id, FirstDay);

        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Test]
    public async Task ProposeAsync_WhenTheOrderIsAlreadyBest_SaysSo()
    {
        Add("A", 0, 9, 10);
        Add("B", 5, 10, 11);
        Add("C", 10, 11, 12);

        var route = await _sut.ProposeAsync(_trip.Id, FirstDay);

        Assert.That(route.Outcome, Is.EqualTo(BestRouteOutcome.AlreadyBest));
        Assert.That(route.Activities.Any(activity => activity.Moved), Is.False);
    }

    [Test]
    public async Task ProposeAsync_WithFewerThanTwoPlacesToMove_SaysSo()
    {
        Add("A", 0, 9, 10);
        Add("Show", 5, 11, 12, BookingStatus.Paid);

        var route = await _sut.ProposeAsync(_trip.Id, FirstDay);

        Assert.That(route.Outcome, Is.EqualTo(BestRouteOutcome.TooFewPlaces));
    }

    [Test]
    public async Task ProposeAsync_WhenTheDayWouldRunPastMidnight_SaysItDoesNotFit()
    {
        Add("A", 0, 20, 21);
        Add("C", 300, 21, 22);
        Add("B", 150, 22, 23);

        var route = await _sut.ProposeAsync(_trip.Id, FirstDay);

        Assert.That(route.Outcome, Is.EqualTo(BestRouteOutcome.DoesNotFit));
    }

    [Test]
    public async Task ProposeAsync_DrivesFarPlacesWhenThereIsNoTransit()
    {
        _routes.GetLegAsync(Arg.Any<GeoPoint>(), Arg.Any<GeoPoint>(), TravelMode.Transit, Arg.Any<CancellationToken>())
            .Returns((TravelLeg?)null);
        Add("A", 0, 9, 10);
        Add("C", 10, 10, 11);
        Add("B", 5, 12, 13);

        var route = await _sut.ProposeAsync(_trip.Id, FirstDay);

        await _routes.Received().GetLegAsync(Arg.Any<GeoPoint>(), Arg.Any<GeoPoint>(), TravelMode.Drive, Arg.Any<CancellationToken>());
        await _routes.DidNotReceive().GetLegAsync(Arg.Any<GeoPoint>(), Arg.Any<GeoPoint>(), TravelMode.Walk, Arg.Any<CancellationToken>());
        Assert.That(route.Outcome, Is.EqualTo(BestRouteOutcome.Shorter));
    }

    [Test]
    public async Task SetTimesAsync_ReschedulesTheDayAndSaves()
    {
        var a = Add("A", 0, 9, 10);
        var b = Add("B", 5, 10, 11);

        await _sut.SetTimesAsync(_trip.Id, FirstDay, new DayTimesDto
        {
            StartTimes =
            [
                new ActivityStartDto { ActivityId = a.Id, StartTime = new TimeOnly(10, 0) },
                new ActivityStartDto { ActivityId = b.Id, StartTime = new TimeOnly(9, 0) },
            ],
        });

        Assert.That(a.TimeSlot.Start, Is.EqualTo(new TimeOnly(10, 0)));
        await _repository.Received(1).UpdateAsync(_trip, Arg.Any<CancellationToken>());
    }
}
