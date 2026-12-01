namespace TripWise.Application.Places;

public sealed record NearbySearch(
    GeoPoint Center,
    double RadiusMeters,
    IReadOnlyList<string> IncludedTypes,
    IReadOnlyList<string> ExcludedPrimaryTypes,
    int MaxResults);
