using TripWise.Application.Places;
using TripWise.Domain;

namespace TripWise.Infrastructure.Places;

public class FakePlaceSearch : IPlaceSearch
{
    public static readonly IReadOnlyList<Place> Places =
    [
        Create("fake-senso-ji", "Senso-ji", "2 Chome-3-1 Asakusa, Taito City, Tokyo, Japan", 35.714765, 139.796655),
        Create("fake-tokyo-skytree", "Tokyo Skytree", "1 Chome-1-2 Oshiage, Sumida City, Tokyo, Japan", 35.710063, 139.810700),
        Create("fake-shibuya-sky", "Shibuya Sky", "2 Chome-24-12 Shibuya, Shibuya City, Tokyo, Japan", 35.658450, 139.702240),
        Create("fake-tsukiji-outer-market", "Tsukiji Outer Market", "4 Chome-16-2 Tsukiji, Chuo City, Tokyo, Japan", 35.665498, 139.770677),
        Create("fake-ueno-park", "Ueno Park", "Uenokoen, Taito City, Tokyo, Japan", 35.714765, 139.773987),
        Create("fake-teamlab-planets", "teamLab Planets TOKYO", "6 Chome-1-16 Toyosu, Koto City, Tokyo, Japan", 35.649222, 139.789792),
        Create("fake-meiji-jingu", "Meiji Jingu", "1-1 Yoyogikamizonocho, Shibuya City, Tokyo, Japan", 35.676398, 139.699326),
        Create("fake-tokyo-tower", "Tokyo Tower", "4 Chome-2-8 Shibakoen, Minato City, Tokyo, Japan", 35.658581, 139.745433),
        Create("fake-fushimi-inari", "Fushimi Inari Taisha", "68 Fukakusa Yabunouchicho, Fushimi Ward, Kyoto, Japan", 34.967140, 135.772672),
        Create("fake-kiyomizu-dera", "Kiyomizu-dera", "1 Chome-294 Kiyomizu, Higashiyama Ward, Kyoto, Japan", 34.994856, 135.785046),
        Create("fake-taipei-101", "Taipei 101", "No. 7, Section 5, Xinyi Road, Xinyi District, Taipei City, Taiwan", 25.033964, 121.564468),
        Create("fake-jiufen", "Jiufen Old Street", "Jishan Street, Ruifang District, New Taipei City, Taiwan", 25.109650, 121.845116),
    ];

    public static readonly IReadOnlyList<Place> NearbyPlaces =
    [
        Create("fake-asakusa-imahan", "Asakusa Imahan", "3 Chome-1-12 Nishiasakusa, Taito City, Tokyo, Japan", 35.713500, 139.791500),
        Create("fake-daikokuya-tempura", "Daikokuya Tempura", "1 Chome-38-10 Asakusa, Taito City, Tokyo, Japan", 35.712200, 139.795500),
        Create("fake-asakusa-yoroiya", "Asakusa Yoroiya Ramen", "1 Chome-36-7 Asakusa, Taito City, Tokyo, Japan", 35.712800, 139.794900),
        Create("fake-kamiya-bar", "Kamiya Bar", "1 Chome-1-1 Asakusa, Taito City, Tokyo, Japan", 35.711000, 139.797200),
        Create("fake-hoppy-street-izakaya", "Asakusa Hoppy Street Izakaya", "2 Chome-5-1 Asakusa, Taito City, Tokyo, Japan", 35.714000, 139.793000),
        Create("fake-cafe-otonova", "Cafe Otonova", "2 Chome-10-5 Nishiasakusa, Taito City, Tokyo, Japan", 35.712500, 139.792500),
        Create("fake-edo-crafts-museum", "Edo Shitamachi Traditional Crafts Museum", "2 Chome-22-13 Asakusa, Taito City, Tokyo, Japan", 35.716000, 139.793500),
        Create("fake-ekimise", "EKIMISE Asakusa", "1 Chome-4-1 Hanakawado, Taito City, Tokyo, Japan", 35.711300, 139.798000),
        Create("fake-sumida-aquarium", "Sumida Aquarium", "1 Chome-1-2 Oshiage, Sumida City, Tokyo, Japan", 35.710100, 139.809400),
        Create("fake-sumida-park", "Sumida Park", "1 Chome-1 Mukojima, Sumida City, Tokyo, Japan", 35.715500, 139.801500),
    ];

    private static readonly Dictionary<string, NearbyDetails> Nearby = new()
    {
        ["fake-senso-ji"] = new(["place_of_worship", "tourist_attraction", "historical_landmark"], 4.5, 81000, null),
        ["fake-tokyo-skytree"] = new(["tourist_attraction"], 4.4, 98000, Daily(10, 0, 21, 0)),
        ["fake-shibuya-sky"] = new(["tourist_attraction"], 4.6, 20000, Daily(10, 0, 22, 30)),
        ["fake-tsukiji-outer-market"] = new(["market", "tourist_attraction"], 4.2, 45000, Daily(6, 0, 14, 0)),
        ["fake-ueno-park"] = new(["park", "tourist_attraction"], 4.3, 60000, null),
        ["fake-teamlab-planets"] = new(["museum", "tourist_attraction"], 4.6, 30000, Daily(9, 0, 22, 0)),
        ["fake-meiji-jingu"] = new(["place_of_worship", "tourist_attraction"], 4.6, 70000, null),
        ["fake-tokyo-tower"] = new(["tourist_attraction"], 4.5, 90000, Daily(9, 0, 23, 0)),
        ["fake-fushimi-inari"] = new(["place_of_worship", "tourist_attraction"], 4.7, 80000, null),
        ["fake-kiyomizu-dera"] = new(["place_of_worship", "tourist_attraction"], 4.6, 50000, Daily(6, 0, 18, 0)),
        ["fake-taipei-101"] = new(["shopping_mall", "tourist_attraction"], 4.5, 90000, Daily(11, 0, 21, 30)),
        ["fake-jiufen"] = new(["tourist_attraction", "market"], 4.3, 40000, null),
        ["fake-asakusa-imahan"] = new(["restaurant"], 4.5, 3200, Daily(11, 30, 21, 30)),
        ["fake-daikokuya-tempura"] = new(["restaurant"], 4.2, 5400, Daily(11, 0, 20, 30)),
        ["fake-asakusa-yoroiya"] = new(["restaurant"], 4.1, 1800, Daily(11, 0, 20, 30)),
        ["fake-kamiya-bar"] = new(["restaurant"], 4.0, 2100, Daily(11, 0, 21, 0, DayOfWeek.Tuesday)),
        ["fake-hoppy-street-izakaya"] = new(["restaurant"], 3.9, 900, Daily(17, 0, 23, 0)),
        ["fake-cafe-otonova"] = new(["cafe"], 4.3, 700, Daily(10, 0, 18, 0)),
        ["fake-edo-crafts-museum"] = new(["museum", "tourist_attraction"], 4.2, 400, Daily(10, 0, 18, 0)),
        ["fake-ekimise"] = new(["shopping_mall", "department_store"], 3.9, 3000, Daily(10, 0, 21, 0)),
        ["fake-sumida-aquarium"] = new(["aquarium", "tourist_attraction"], 4.3, 9000, Daily(9, 0, 21, 0)),
        ["fake-sumida-park"] = new(["park", "tourist_attraction"], 4.2, 7000, null),
    };

    public static readonly IReadOnlyList<Place> Destinations =
    [
        Create("fake-city-tokyo", "Tokyo", "Japan", 35.676191, 139.650311),
        Create("fake-city-kyoto", "Kyoto", "Japan", 35.011564, 135.768149),
        Create("fake-city-osaka", "Osaka", "Japan", 34.693738, 135.502165),
        Create("fake-city-taipei", "Taipei", "Taiwan", 25.032969, 121.565418),
        Create("fake-city-seoul", "Seoul", "South Korea", 37.566535, 126.977969),
        Create("fake-city-bangkok", "Bangkok", "Thailand", 13.756331, 100.501765),
    ];

    public Task<IReadOnlyList<PlaceSuggestion>> AutocompleteAsync(
        string query,
        string? sessionToken,
        GeoPoint? near,
        PlaceSearchKind kind = PlaceSearchKind.Any,
        CancellationToken cancellationToken = default)
    {
        var candidates = kind == PlaceSearchKind.Destination ? Destinations : Places;
        IReadOnlyList<PlaceSuggestion> suggestions = candidates
            .Where(place =>
                place.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                || place.Address.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Select(place => new PlaceSuggestion(place.PlaceId, place.Name, place.Address))
            .Take(6)
            .ToList();

        return Task.FromResult(suggestions);
    }

    public Task<Place?> GetDetailsAsync(
        string placeId,
        string? sessionToken,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Places.Concat(NearbyPlaces).Concat(Destinations).FirstOrDefault(place => place.PlaceId == placeId));

    public Task<Place?> FindAsync(string text, GeoPoint? near, CancellationToken cancellationToken = default) =>
        Task.FromResult(Places.FirstOrDefault(place =>
            text.StartsWith(place.Name, StringComparison.OrdinalIgnoreCase)
            || place.Name.StartsWith(text, StringComparison.OrdinalIgnoreCase)));

    public Task<Place?> FindNearestAsync(string name, GeoPoint near, CancellationToken cancellationToken = default) =>
        Task.FromResult(Places
            .Where(place => place.Name.Contains(name, StringComparison.OrdinalIgnoreCase))
            .MinBy(place => near.DistanceMetersTo(new GeoPoint(place.Latitude, place.Longitude))));

    public Task<IReadOnlyList<NearbyPlace>> SearchNearbyAsync(
        NearbySearch search,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<NearbyPlace> results = Places
            .Concat(NearbyPlaces)
            .Select(place => (
                Place: place,
                Details: Nearby[place.PlaceId],
                Distance: search.Center.DistanceMetersTo(new GeoPoint(place.Latitude, place.Longitude))))
            .Where(entry => entry.Distance <= search.RadiusMeters)
            .Where(entry => search.IncludedTypes.Count == 0 || entry.Details.Types.Any(search.IncludedTypes.Contains))
            .Where(entry => !search.ExcludedPrimaryTypes.Contains(entry.Details.Types[0]))
            .OrderBy(entry => entry.Distance)
            .Take(search.MaxResults)
            .Select(entry => new NearbyPlace(entry.Place, entry.Details.Rating, entry.Details.RatingCount, entry.Details.Hours))
            .ToList();

        return Task.FromResult(results);
    }

    private static OpeningHours Daily(int openHour, int openMinute, int closeHour, int closeMinute, params DayOfWeek[] closedOn) =>
        new(Enum.GetValues<DayOfWeek>()
            .Except(closedOn)
            .Select(day => new OpeningPeriod(
                new WeeklyTime(day, new TimeOnly(openHour, openMinute)),
                new WeeklyTime(day, new TimeOnly(closeHour, closeMinute))))
            .ToList());

    private sealed record NearbyDetails(string[] Types, double? Rating, int? RatingCount, OpeningHours? Hours);

    private static Place Create(string placeId, string name, string address, double latitude, double longitude) =>
        new(
            placeId,
            name,
            address,
            latitude,
            longitude,
            $"https://www.google.com/maps/search/?api=1&query={latitude},{longitude}");
}
