using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TripWise.Application.Places;
using TripWise.Application.Travel;
using TripWise.Domain;
using TripWise.Infrastructure.Places;

namespace TripWise.Infrastructure.Travel;

public class GoogleRouteProvider(
    HttpClient httpClient,
    IOptions<GooglePlacesOptions> placesOptions,
    ILogger<GoogleRouteProvider> logger) : IRouteProvider
{
    private const string Fields = "routes.duration,routes.distanceMeters,routes.legs.steps.travelMode";

    public async Task<TravelLeg?> GetLegAsync(GeoPoint from, GeoPoint to, TravelMode mode, CancellationToken cancellationToken = default)
    {
        var body = new RouteRequest
        {
            Origin = Waypoint.At(from),
            Destination = Waypoint.At(to),
            TravelMode = mode switch
            {
                TravelMode.Walk => "WALK",
                TravelMode.Drive => "DRIVE",
                _ => "TRANSIT",
            },
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "./directions/v2:computeRoutes")
        {
            Content = JsonContent.Create(body),
        };
        request.Headers.Add("X-Goog-Api-Key", placesOptions.Value.ApiKey);
        request.Headers.Add("X-Goog-FieldMask", Fields);

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Google Routes returned {StatusCode}", (int)response.StatusCode);
                return null;
            }

            var route = (await response.Content.ReadFromJsonAsync<RouteResponse>(cancellationToken))?.Routes?.FirstOrDefault();

            if (route?.Duration is null)
            {
                return null;
            }

            var transitSteps = (route.Legs ?? [])
                .SelectMany(leg => leg.Steps ?? [])
                .Count(step => step.TravelMode == "TRANSIT");

            return new TravelLeg(
                mode,
                route.DistanceMeters ?? 0,
                ParseDuration(route.Duration),
                Math.Max(0, transitSteps - 1));
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            logger.LogWarning(exception, "Google Routes could not be reached");
            return null;
        }
    }

    private static TimeSpan ParseDuration(string duration) =>
        TimeSpan.FromSeconds(double.Parse(duration.TrimEnd('s'), CultureInfo.InvariantCulture));

    private sealed class RouteRequest
    {
        [JsonPropertyName("origin")]
        public Waypoint Origin { get; init; } = null!;

        [JsonPropertyName("destination")]
        public Waypoint Destination { get; init; } = null!;

        [JsonPropertyName("travelMode")]
        public string TravelMode { get; init; } = "TRANSIT";
    }

    private sealed class Waypoint
    {
        [JsonPropertyName("location")]
        public WaypointLocation Location { get; init; } = null!;

        public static Waypoint At(GeoPoint point) => new()
        {
            Location = new WaypointLocation { LatLng = new LatLng { Latitude = point.Latitude, Longitude = point.Longitude } },
        };
    }

    private sealed class WaypointLocation
    {
        [JsonPropertyName("latLng")]
        public LatLng LatLng { get; init; } = null!;
    }

    private sealed class LatLng
    {
        [JsonPropertyName("latitude")]
        public double Latitude { get; init; }

        [JsonPropertyName("longitude")]
        public double Longitude { get; init; }
    }

    private sealed class RouteResponse
    {
        [JsonPropertyName("routes")]
        public List<Route>? Routes { get; init; }
    }

    private sealed class Route
    {
        [JsonPropertyName("duration")]
        public string? Duration { get; init; }

        [JsonPropertyName("distanceMeters")]
        public int? DistanceMeters { get; init; }

        [JsonPropertyName("legs")]
        public List<RouteLeg>? Legs { get; init; }
    }

    private sealed class RouteLeg
    {
        [JsonPropertyName("steps")]
        public List<RouteStep>? Steps { get; init; }
    }

    private sealed class RouteStep
    {
        [JsonPropertyName("travelMode")]
        public string? TravelMode { get; init; }
    }
}
