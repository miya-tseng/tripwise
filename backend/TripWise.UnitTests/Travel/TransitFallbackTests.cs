using TripWise.Application.Places;
using TripWise.Application.Travel;
using TripWise.Domain;

namespace TripWise.UnitTests.Travel;

public class TransitFallbackTests
{
    private static GeoPoint At(double kilometersEast) => new(0, kilometersEast / 111.32);

    [TestCase(0.5, TravelMode.Walk)]
    [TestCase(1.9, TravelMode.Walk)]
    [TestCase(2.5, TravelMode.Drive)]
    [TestCase(12, TravelMode.Drive)]
    public void ModeFor_WalksShortDistancesAndDrivesLongerOnes(double kilometers, TravelMode mode)
    {
        Assert.That(TransitFallback.ModeFor(At(0), At(kilometers)), Is.EqualTo(mode));
    }
}
