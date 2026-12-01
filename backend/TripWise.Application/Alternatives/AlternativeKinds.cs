using TripWise.Domain;

namespace TripWise.Application.Alternatives;

public sealed record AlternativeKinds(IReadOnlyList<string> IncludedTypes, IReadOnlyList<string> ExcludedPrimaryTypes)
{
    public static readonly IReadOnlyList<string> OutdoorTypes =
    [
        "park",
        "national_park",
        "dog_park",
        "zoo",
        "amusement_park",
        "water_park",
        "hiking_area",
        "campground",
        "marina",
    ];

    private static readonly IReadOnlyList<string> GeneralIndoor =
        ["museum", "art_gallery", "aquarium", "shopping_mall", "cafe"];

    private static readonly Dictionary<ActivityCategory, IReadOnlyList<string>> SameKind = new()
    {
        [ActivityCategory.Food] = ["restaurant", "cafe"],
        [ActivityCategory.Sightseeing] = ["tourist_attraction", "museum", "art_gallery", "historical_landmark", "park"],
        [ActivityCategory.Shopping] = ["shopping_mall", "department_store", "market", "gift_shop", "book_store"],
        [ActivityCategory.Experience] = ["amusement_park", "aquarium", "zoo", "spa", "movie_theater", "bowling_alley", "amusement_center"],
        [ActivityCategory.Transport] = ["train_station", "subway_station", "bus_station"],
        [ActivityCategory.Other] = ["tourist_attraction", "museum", "park", "shopping_mall", "cafe", "restaurant"],
    };

    private static readonly Dictionary<ActivityCategory, IReadOnlyList<string>> Indoor = new()
    {
        [ActivityCategory.Food] = ["restaurant", "cafe"],
        [ActivityCategory.Sightseeing] = ["museum", "art_gallery", "aquarium", "shopping_mall"],
        [ActivityCategory.Shopping] = ["shopping_mall", "department_store", "book_store"],
        [ActivityCategory.Experience] = ["aquarium", "museum", "movie_theater", "spa", "bowling_alley", "amusement_center"],
        [ActivityCategory.Transport] = ["train_station", "subway_station"],
        [ActivityCategory.Other] = GeneralIndoor,
    };

    public static AlternativeKinds For(ActivityCategory category, AlternativeReason reason) =>
        reason == AlternativeReason.Raining
            ? new AlternativeKinds(Indoor.GetValueOrDefault(category, GeneralIndoor), OutdoorTypes)
            : new AlternativeKinds(SameKind.GetValueOrDefault(category, SameKind[ActivityCategory.Other]), []);
}
