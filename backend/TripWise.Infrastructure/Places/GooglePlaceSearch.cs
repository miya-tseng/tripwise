using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TripWise.Application;
using TripWise.Application.Places;
using TripWise.Domain;

namespace TripWise.Infrastructure.Places;

public class GooglePlaceSearch(
    HttpClient httpClient,
    IOptions<GooglePlacesOptions> options,
    ILogger<GooglePlaceSearch> logger) : IPlaceSearch
{
    private const int NearestCandidates = 5;
    private const string UnavailableMessage = "Place search is unavailable right now. Please try again later.";
    private const string AutocompleteFields = "suggestions.placePrediction.placeId,suggestions.placePrediction.structuredFormat";
    private const string DetailsFields = "id,displayName,formattedAddress,location,googleMapsUri";
    private const string TextSearchFields = "places.id,places.displayName,places.formattedAddress,places.location,places.googleMapsUri";
    private const string NearbySearchFields = TextSearchFields
        + ",places.rating,places.userRatingCount,places.regularOpeningHours.periods,places.businessStatus";
    private const string OperationalStatus = "OPERATIONAL";
    private const int MaxNearbyResults = 20;

    public async Task<IReadOnlyList<PlaceSuggestion>> AutocompleteAsync(
        string query,
        string? sessionToken,
        GeoPoint? near,
        PlaceSearchKind kind = PlaceSearchKind.Any,
        CancellationToken cancellationToken = default)
    {
        var body = new AutocompleteRequest
        {
            Input = query,
            SessionToken = sessionToken,
            LanguageCode = options.Value.LanguageCode,
            IncludedPrimaryTypes = kind == PlaceSearchKind.Destination ? ["(regions)"] : null,
            LocationBias = near is null
                ? null
                : new LocationBias
                {
                    Circle = new Circle
                    {
                        Center = new LatLng { Latitude = near.Latitude, Longitude = near.Longitude },
                        Radius = options.Value.BiasRadiusMeters,
                    },
                },
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "./places:autocomplete")
        {
            Content = JsonContent.Create(body),
        };
        request.Headers.Add("X-Goog-FieldMask", AutocompleteFields);

        var response = await SendAsync<AutocompleteResponse>(request, cancellationToken);

        return (response?.Suggestions ?? [])
            .Select(suggestion => suggestion.PlacePrediction)
            .Where(prediction => prediction?.PlaceId is not null)
            .Select(prediction => new PlaceSuggestion(
                prediction!.PlaceId!,
                prediction.StructuredFormat?.MainText?.Text ?? string.Empty,
                prediction.StructuredFormat?.SecondaryText?.Text ?? string.Empty))
            .Where(suggestion => suggestion.Name.Length > 0)
            .Take(options.Value.MaxSuggestions)
            .ToList();
    }

    public async Task<Place?> GetDetailsAsync(
        string placeId,
        string? sessionToken,
        CancellationToken cancellationToken = default)
    {
        var query = $"languageCode={Uri.EscapeDataString(options.Value.LanguageCode)}";

        if (!string.IsNullOrWhiteSpace(sessionToken))
        {
            query += $"&sessionToken={Uri.EscapeDataString(sessionToken)}";
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"places/{Uri.EscapeDataString(placeId)}?{query}");
        request.Headers.Add("X-Goog-FieldMask", DetailsFields);

        var details = await SendAsync<PlaceDetails>(request, cancellationToken, notFoundAsNull: true);

        return details is null ? null : ToPlace(details);
    }

    public async Task<Place?> FindAsync(string text, GeoPoint? near, CancellationToken cancellationToken = default)
    {
        var body = new TextSearchRequest
        {
            TextQuery = text,
            LanguageCode = options.Value.LanguageCode,
            PageSize = near is null ? 1 : NearestCandidates,
            LocationBias = near is null
                ? null
                : new LocationBias
                {
                    Circle = new Circle
                    {
                        Center = new LatLng { Latitude = near.Latitude, Longitude = near.Longitude },
                        Radius = options.Value.BiasRadiusMeters,
                    },
                },
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "./places:searchText")
        {
            Content = JsonContent.Create(body),
        };
        request.Headers.Add("X-Goog-FieldMask", TextSearchFields);

        var response = await SendAsync<TextSearchResponse>(request, cancellationToken);
        var places = (response?.Places ?? []).Select(ToPlace).OfType<Place>().ToList();

        return near is null ? places.FirstOrDefault() : NearestMatch(places, text, near);
    }

    public async Task<Place?> FindNearestAsync(string name, GeoPoint near, CancellationToken cancellationToken = default)
    {
        var body = new TextSearchRequest
        {
            TextQuery = name,
            LanguageCode = options.Value.LanguageCode,
            PageSize = NearestCandidates,
            RankPreference = "DISTANCE",
            LocationBias = new LocationBias
            {
                Circle = new Circle
                {
                    Center = new LatLng { Latitude = near.Latitude, Longitude = near.Longitude },
                    Radius = options.Value.BiasRadiusMeters,
                },
            },
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "./places:searchText")
        {
            Content = JsonContent.Create(body),
        };
        request.Headers.Add("X-Goog-FieldMask", TextSearchFields);

        var response = await SendAsync<TextSearchResponse>(request, cancellationToken);
        var places = (response?.Places ?? []).Select(ToPlace).OfType<Place>().ToList();
        var match = NearestMatch(places, name, near);

        return match is not null && Matches(match, name) ? match : null;
    }

    private static bool Matches(Place place, string text)
    {
        var name = Simplify(text.Split(',')[0]);
        var candidate = Simplify(place.Name);
        return name.Length > 0
            && (candidate.Contains(name, StringComparison.OrdinalIgnoreCase) || name.Contains(candidate, StringComparison.OrdinalIgnoreCase));
    }

    public static Place? NearestMatch(IReadOnlyList<Place> places, string text, GeoPoint near)
    {
        var matching = places.Where(place => Matches(place, text)).ToList();

        return matching.Count == 0
            ? places.FirstOrDefault()
            : matching.MinBy(place => near.DistanceMetersTo(new GeoPoint(place.Latitude, place.Longitude)));
    }

    private static string Simplify(string text) => new([.. text.Where(char.IsLetterOrDigit)]);

    public async Task<IReadOnlyList<NearbyPlace>> SearchNearbyAsync(
        NearbySearch search,
        CancellationToken cancellationToken = default)
    {
        var body = new NearbySearchRequest
        {
            IncludedTypes = search.IncludedTypes.Count == 0 ? null : search.IncludedTypes.ToArray(),
            ExcludedPrimaryTypes = search.ExcludedPrimaryTypes.Count == 0 ? null : search.ExcludedPrimaryTypes.ToArray(),
            MaxResultCount = Math.Clamp(search.MaxResults, 1, MaxNearbyResults),
            LanguageCode = options.Value.LanguageCode,
            LocationRestriction = new LocationBias
            {
                Circle = new Circle
                {
                    Center = new LatLng { Latitude = search.Center.Latitude, Longitude = search.Center.Longitude },
                    Radius = search.RadiusMeters,
                },
            },
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "./places:searchNearby")
        {
            Content = JsonContent.Create(body),
        };
        request.Headers.Add("X-Goog-FieldMask", NearbySearchFields);

        var response = await SendAsync<TextSearchResponse>(request, cancellationToken);

        return (response?.Places ?? [])
            .Where(details => details.BusinessStatus is null or OperationalStatus)
            .Select(details => (Details: details, Place: ToPlace(details)))
            .Where(entry => entry.Place is not null)
            .Select(entry => new NearbyPlace(
                entry.Place!,
                entry.Details.Rating,
                entry.Details.UserRatingCount,
                ToOpeningHours(entry.Details.RegularOpeningHours)))
            .ToList();
    }

    private static OpeningHours? ToOpeningHours(RegularOpeningHours? hours)
    {
        var periods = (hours?.Periods ?? [])
            .Where(period => period.Open is not null)
            .Select(period => new OpeningPeriod(ToWeeklyTime(period.Open!), period.Close is null ? null : ToWeeklyTime(period.Close)))
            .ToList();

        return periods.Count == 0 ? null : new OpeningHours(periods);
    }

    private static WeeklyTime ToWeeklyTime(PeriodPoint point) =>
        new((DayOfWeek)(point.Day % 7), new TimeOnly(Math.Clamp(point.Hour, 0, 23), Math.Clamp(point.Minute, 0, 59)));

    private static Place? ToPlace(PlaceDetails details)
    {
        if (details.Id is null || details.Location is null || details.GoogleMapsUri is null || details.DisplayName?.Text is null)
        {
            return null;
        }

        return new Place(
            details.Id,
            details.DisplayName.Text,
            details.FormattedAddress ?? string.Empty,
            details.Location.Latitude,
            details.Location.Longitude,
            details.GoogleMapsUri);
    }

    private async Task<T?> SendAsync<T>(
        HttpRequestMessage request,
        CancellationToken cancellationToken,
        bool notFoundAsNull = false)
        where T : class
    {
        request.Headers.Add("X-Goog-Api-Key", options.Value.ApiKey);

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);

            if (notFoundAsNull && response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
            {
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Google Places returned {StatusCode}", (int)response.StatusCode);
                throw new ExternalServiceUnavailableException(UnavailableMessage);
            }

            return await response.Content.ReadFromJsonAsync<T>(cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            logger.LogWarning(exception, "Google Places could not be reached");
            throw new ExternalServiceUnavailableException(UnavailableMessage, exception);
        }
    }

    private sealed class AutocompleteRequest
    {
        [JsonPropertyName("input")]
        public string Input { get; set; } = string.Empty;

        [JsonPropertyName("sessionToken")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? SessionToken { get; set; }

        [JsonPropertyName("languageCode")]
        public string LanguageCode { get; set; } = string.Empty;

        [JsonPropertyName("includedPrimaryTypes")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string[]? IncludedPrimaryTypes { get; set; }

        [JsonPropertyName("locationBias")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public LocationBias? LocationBias { get; set; }
    }

    private sealed class TextSearchRequest
    {
        [JsonPropertyName("textQuery")]
        public string TextQuery { get; set; } = string.Empty;

        [JsonPropertyName("languageCode")]
        public string LanguageCode { get; set; } = string.Empty;

        [JsonPropertyName("pageSize")]
        public int PageSize { get; set; }

        [JsonPropertyName("rankPreference")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? RankPreference { get; set; }

        [JsonPropertyName("locationBias")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public LocationBias? LocationBias { get; set; }
    }

    private sealed class NearbySearchRequest
    {
        [JsonPropertyName("includedTypes")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string[]? IncludedTypes { get; set; }

        [JsonPropertyName("excludedPrimaryTypes")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string[]? ExcludedPrimaryTypes { get; set; }

        [JsonPropertyName("maxResultCount")]
        public int MaxResultCount { get; set; }

        [JsonPropertyName("languageCode")]
        public string LanguageCode { get; set; } = string.Empty;

        [JsonPropertyName("locationRestriction")]
        public LocationBias LocationRestriction { get; set; } = new();
    }

    private sealed class TextSearchResponse
    {
        [JsonPropertyName("places")]
        public List<PlaceDetails>? Places { get; set; }
    }

    private sealed class LocationBias
    {
        [JsonPropertyName("circle")]
        public Circle Circle { get; set; } = new();
    }

    private sealed class Circle
    {
        [JsonPropertyName("center")]
        public LatLng Center { get; set; } = new();

        [JsonPropertyName("radius")]
        public double Radius { get; set; }
    }

    private sealed class LatLng
    {
        [JsonPropertyName("latitude")]
        public double Latitude { get; set; }

        [JsonPropertyName("longitude")]
        public double Longitude { get; set; }
    }

    private sealed class AutocompleteResponse
    {
        [JsonPropertyName("suggestions")]
        public List<Suggestion>? Suggestions { get; set; }
    }

    private sealed class Suggestion
    {
        [JsonPropertyName("placePrediction")]
        public PlacePrediction? PlacePrediction { get; set; }
    }

    private sealed class PlacePrediction
    {
        [JsonPropertyName("placeId")]
        public string? PlaceId { get; set; }

        [JsonPropertyName("structuredFormat")]
        public StructuredFormat? StructuredFormat { get; set; }
    }

    private sealed class StructuredFormat
    {
        [JsonPropertyName("mainText")]
        public LocalizedText? MainText { get; set; }

        [JsonPropertyName("secondaryText")]
        public LocalizedText? SecondaryText { get; set; }
    }

    private sealed class LocalizedText
    {
        [JsonPropertyName("text")]
        public string? Text { get; set; }
    }

    private sealed class PlaceDetails
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("displayName")]
        public LocalizedText? DisplayName { get; set; }

        [JsonPropertyName("formattedAddress")]
        public string? FormattedAddress { get; set; }

        [JsonPropertyName("location")]
        public LatLng? Location { get; set; }

        [JsonPropertyName("googleMapsUri")]
        public string? GoogleMapsUri { get; set; }

        [JsonPropertyName("rating")]
        public double? Rating { get; set; }

        [JsonPropertyName("userRatingCount")]
        public int? UserRatingCount { get; set; }

        [JsonPropertyName("businessStatus")]
        public string? BusinessStatus { get; set; }

        [JsonPropertyName("regularOpeningHours")]
        public RegularOpeningHours? RegularOpeningHours { get; set; }
    }

    private sealed class RegularOpeningHours
    {
        [JsonPropertyName("periods")]
        public List<Period>? Periods { get; set; }
    }

    private sealed class Period
    {
        [JsonPropertyName("open")]
        public PeriodPoint? Open { get; set; }

        [JsonPropertyName("close")]
        public PeriodPoint? Close { get; set; }
    }

    private sealed class PeriodPoint
    {
        [JsonPropertyName("day")]
        public int Day { get; set; }

        [JsonPropertyName("hour")]
        public int Hour { get; set; }

        [JsonPropertyName("minute")]
        public int Minute { get; set; }
    }
}
