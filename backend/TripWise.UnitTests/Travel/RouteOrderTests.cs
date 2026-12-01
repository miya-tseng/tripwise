using TripWise.Application.Places;
using TripWise.Application.Travel;

namespace TripWise.UnitTests.Travel;

public class RouteOrderTests
{
    private static GeoPoint At(double kilometersEast) => new(0, kilometersEast / 111.32);

    [Test]
    public void Shortest_VisitsPlacesInALineInOrder()
    {
        var stops = new[] { At(0), At(3), At(1), At(2) };

        var order = RouteOrder.Shortest(stops);

        Assert.That(order, Is.EqualTo(new[] { 0, 2, 3, 1 }).Or.EqualTo(new[] { 1, 3, 2, 0 }));
    }

    [Test]
    public void Shortest_StartsNearTheMorningStayAndEndsNearTheEveningStay()
    {
        var stops = new[] { At(5), At(1), At(3) };

        var order = RouteOrder.Shortest(stops, start: At(0), end: At(6));

        Assert.That(order, Is.EqualTo(new[] { 1, 2, 0 }));
    }

    [Test]
    public void Shortest_WithManyPlaces_IsNotLongerThanVisitingThemInTheGivenOrder()
    {
        var random = new Random(7);
        var stops = Enumerable.Range(0, 12).Select(_ => new GeoPoint(random.NextDouble(), random.NextDouble())).ToList();

        var order = RouteOrder.Shortest(stops);

        Assert.That(order, Is.EquivalentTo(Enumerable.Range(0, 12)));
        Assert.That(
            RouteOrder.Length(order, stops, null, null),
            Is.LessThanOrEqualTo(RouteOrder.Length([.. Enumerable.Range(0, 12)], stops, null, null)));
    }

    [Test]
    public void Shortest_WithOnePlace_KeepsIt()
    {
        Assert.That(RouteOrder.Shortest([At(1)]), Is.EqualTo(new[] { 0 }));
    }

    [Test]
    public void Meters_MeasuresTheDistanceOnEarth()
    {
        Assert.That(RouteOrder.Meters(At(0), At(1)), Is.EqualTo(1000).Within(5));
    }
}
