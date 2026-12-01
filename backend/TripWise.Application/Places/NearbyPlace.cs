using TripWise.Domain;

namespace TripWise.Application.Places;

public sealed record NearbyPlace(
    Place Place,
    double? Rating = null,
    int? RatingCount = null,
    OpeningHours? OpeningHours = null);
