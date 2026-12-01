using TripWise.Application.Alternatives;
using TripWise.Application.Places;
using TripWise.Domain;

namespace TripWise.UnitTests.Alternatives;

public class AlternativeKindsTests
{
    private static readonly string[] IndoorTypes =
    [
        "restaurant", "cafe", "museum", "art_gallery", "aquarium", "shopping_mall", "department_store",
        "book_store", "movie_theater", "spa", "bowling_alley", "amusement_center", "train_station", "subway_station",
    ];

    [TestCase(AlternativeReason.Other)]
    [TestCase(AlternativeReason.Closed)]
    public void For_Food_LooksForRestaurants(AlternativeReason reason)
    {
        var kinds = AlternativeKinds.For(ActivityCategory.Food, reason);

        Assert.Multiple(() =>
        {
            Assert.That(kinds.IncludedTypes, Does.Contain("restaurant"));
            Assert.That(kinds.ExcludedPrimaryTypes, Is.Empty);
        });
    }

    [Test]
    public void For_SightseeingOnADryDay_IncludesOutdoorPlaces()
    {
        var kinds = AlternativeKinds.For(ActivityCategory.Sightseeing, AlternativeReason.Other);

        Assert.That(kinds.IncludedTypes, Is.SupersetOf(new[] { "tourist_attraction", "park" }));
    }

    [Test]
    public void For_Raining_OnlyLooksForIndoorPlaces([Values] ActivityCategory category)
    {
        var kinds = AlternativeKinds.For(category, AlternativeReason.Raining);

        Assert.Multiple(() =>
        {
            Assert.That(kinds.IncludedTypes, Is.Not.Empty);
            Assert.That(kinds.IncludedTypes, Is.SubsetOf(IndoorTypes));
            Assert.That(kinds.ExcludedPrimaryTypes, Is.EquivalentTo(AlternativeKinds.OutdoorTypes));
        });
    }

    [Test]
    public void For_EveryCategory_HasPlaceTypes([Values] ActivityCategory category)
    {
        Assert.That(AlternativeKinds.For(category, AlternativeReason.Other).IncludedTypes, Is.Not.Empty);
    }

    [Test]
    public void DistanceMetersTo_UsesTheGreatCircleDistance()
    {
        var sensoJi = new GeoPoint(35.714765, 139.796655);
        var skytree = new GeoPoint(35.710063, 139.810700);

        Assert.Multiple(() =>
        {
            Assert.That(sensoJi.DistanceMetersTo(skytree), Is.InRange(1_350, 1_400));
            Assert.That(sensoJi.DistanceMetersTo(sensoJi), Is.Zero);
        });
    }
}
