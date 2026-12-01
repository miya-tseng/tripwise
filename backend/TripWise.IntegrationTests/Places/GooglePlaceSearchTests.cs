using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TripWise.Application;
using TripWise.Application.Places;
using TripWise.Infrastructure.Places;

namespace TripWise.IntegrationTests.Places;

public class GooglePlaceSearchTests
{
    private const string AutocompleteBody = """
        {
          "suggestions": [
            {
              "placePrediction": {
                "placeId": "ChIJ8T1GpMGOGGARDYGSgpooDWw",
                "structuredFormat": {
                  "mainText": { "text": "淺草寺" },
                  "secondaryText": { "text": "日本東京都台東區淺草" }
                }
              }
            },
            { "queryPrediction": { "text": { "text": "senso ji restaurants" } } }
          ]
        }
        """;

    private const string DetailsBody = """
        {
          "id": "ChIJ8T1GpMGOGGARDYGSgpooDWw",
          "displayName": { "text": "淺草寺", "languageCode": "zh-TW" },
          "formattedAddress": "2 Chome-3-1 Asakusa, Taito City, Tokyo 111-0032日本",
          "location": { "latitude": 35.7147651, "longitude": 139.7966553 },
          "googleMapsUri": "https://maps.google.com/?cid=7787212617349009677"
        }
        """;

    private StubHandler _handler = null!;
    private GooglePlaceSearch _search = null!;

    [SetUp]
    public void SetUp()
    {
        _handler = new StubHandler();
        var options = new GooglePlacesOptions { ApiKey = "test-key" };
        var httpClient = new HttpClient(_handler) { BaseAddress = options.BaseUrl };
        _search = new GooglePlaceSearch(httpClient, Options.Create(options), NullLogger<GooglePlaceSearch>.Instance);
    }

    [TearDown]
    public void TearDown() => _handler.Dispose();

    [Test]
    public async Task AutocompleteAsync_PostsTheQueryWithKeyFieldMaskAndSession()
    {
        _handler.Respond(HttpStatusCode.OK, AutocompleteBody);

        await _search.AutocompleteAsync("senso", "session-1", new GeoPoint(35.7, 139.8));

        var request = _handler.Requests.Single();
        var body = JsonDocument.Parse(request.Body!).RootElement;
        Assert.Multiple(() =>
        {
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
            Assert.That(request.Uri, Is.EqualTo("https://places.googleapis.com/v1/places:autocomplete"));
            Assert.That(request.Headers["X-Goog-Api-Key"], Is.EqualTo("test-key"));
            Assert.That(request.Headers["X-Goog-FieldMask"], Does.Contain("suggestions.placePrediction.placeId"));
            Assert.That(body.GetProperty("input").GetString(), Is.EqualTo("senso"));
            Assert.That(body.GetProperty("sessionToken").GetString(), Is.EqualTo("session-1"));
            Assert.That(body.GetProperty("languageCode").GetString(), Is.EqualTo("zh-TW"));
            Assert.That(body.GetProperty("locationBias").GetProperty("circle").GetProperty("center").GetProperty("latitude").GetDouble(), Is.EqualTo(35.7));
            Assert.That(body.GetProperty("locationBias").GetProperty("circle").GetProperty("radius").GetDouble(), Is.EqualTo(50_000));
        });
    }

    [Test]
    public async Task AutocompleteAsync_WithoutLocationOrSession_OmitsThem()
    {
        _handler.Respond(HttpStatusCode.OK, AutocompleteBody);

        await _search.AutocompleteAsync("senso", null, null);

        var body = JsonDocument.Parse(_handler.Requests.Single().Body!).RootElement;
        Assert.Multiple(() =>
        {
            Assert.That(body.TryGetProperty("locationBias", out _), Is.False);
            Assert.That(body.TryGetProperty("sessionToken", out _), Is.False);
            Assert.That(body.TryGetProperty("includedPrimaryTypes", out _), Is.False);
        });
    }

    [Test]
    public async Task AutocompleteAsync_ForDestinations_LimitsResultsToRegions()
    {
        _handler.Respond(HttpStatusCode.OK, AutocompleteBody);

        await _search.AutocompleteAsync("tok", null, null, PlaceSearchKind.Destination);

        var body = JsonDocument.Parse(_handler.Requests.Single().Body!).RootElement;
        Assert.That(
            body.GetProperty("includedPrimaryTypes").EnumerateArray().Select(type => type.GetString()),
            Is.EqualTo(new[] { "(regions)" }));
    }

    [Test]
    public async Task AutocompleteAsync_ReturnsPlacePredictionsOnly()
    {
        _handler.Respond(HttpStatusCode.OK, AutocompleteBody);

        var suggestions = await _search.AutocompleteAsync("senso", null, null);

        Assert.That(suggestions, Is.EqualTo(new[]
        {
            new PlaceSuggestion("ChIJ8T1GpMGOGGARDYGSgpooDWw", "淺草寺", "日本東京都台東區淺草"),
        }));
    }

    [Test]
    public async Task AutocompleteAsync_WithNoSuggestions_ReturnsEmpty()
    {
        _handler.Respond(HttpStatusCode.OK, "{}");

        Assert.That(await _search.AutocompleteAsync("zzzz", null, null), Is.Empty);
    }

    [Test]
    public async Task GetDetailsAsync_RequestsTheFieldsWithLanguageAndSession()
    {
        _handler.Respond(HttpStatusCode.OK, DetailsBody);

        await _search.GetDetailsAsync("ChIJ8T1GpMGOGGARDYGSgpooDWw", "session-1");

        var request = _handler.Requests.Single();
        Assert.Multiple(() =>
        {
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
            Assert.That(request.Uri, Is.EqualTo("https://places.googleapis.com/v1/places/ChIJ8T1GpMGOGGARDYGSgpooDWw?languageCode=zh-TW&sessionToken=session-1"));
            Assert.That(request.Headers["X-Goog-FieldMask"], Is.EqualTo("id,displayName,formattedAddress,location,googleMapsUri"));
            Assert.That(request.Headers["X-Goog-Api-Key"], Is.EqualTo("test-key"));
        });
    }

    [Test]
    public async Task GetDetailsAsync_MapsThePlace()
    {
        _handler.Respond(HttpStatusCode.OK, DetailsBody);

        var place = await _search.GetDetailsAsync("ChIJ8T1GpMGOGGARDYGSgpooDWw", null);

        Assert.Multiple(() =>
        {
            Assert.That(place!.PlaceId, Is.EqualTo("ChIJ8T1GpMGOGGARDYGSgpooDWw"));
            Assert.That(place.Name, Is.EqualTo("淺草寺"));
            Assert.That(place.Address, Does.StartWith("2 Chome-3-1 Asakusa"));
            Assert.That(place.Latitude, Is.EqualTo(35.7147651));
            Assert.That(place.Longitude, Is.EqualTo(139.7966553));
            Assert.That(place.GoogleMapsUri, Is.EqualTo("https://maps.google.com/?cid=7787212617349009677"));
        });
    }

    [TestCase(HttpStatusCode.NotFound)]
    [TestCase(HttpStatusCode.BadRequest)]
    public async Task GetDetailsAsync_ForUnknownPlace_ReturnsNull(HttpStatusCode status)
    {
        _handler.Respond(status, """{ "error": { "status": "NOT_FOUND" } }""");

        Assert.That(await _search.GetDetailsAsync("unknown", null), Is.Null);
    }

    [TestCase(HttpStatusCode.InternalServerError)]
    [TestCase(HttpStatusCode.Forbidden)]
    [TestCase(HttpStatusCode.TooManyRequests)]
    public void AutocompleteAsync_WhenGoogleFails_ThrowsUnavailable(HttpStatusCode status)
    {
        _handler.Respond(status, "{}");

        Assert.ThrowsAsync<ExternalServiceUnavailableException>(() => _search.AutocompleteAsync("senso", null, null));
    }

    [Test]
    public void GetDetailsAsync_WhenGoogleCannotBeReached_ThrowsUnavailable()
    {
        _handler.Throw(new HttpRequestException("connection refused"));

        Assert.ThrowsAsync<ExternalServiceUnavailableException>(() => _search.GetDetailsAsync("id", null));
    }

    [Test]
    public async Task FindAsync_PostsATextSearchForOnePlaceNearTheLocation()
    {
        _handler.Respond(HttpStatusCode.OK, $$"""{ "places": [ {{DetailsBody}} ] }""");

        var place = await _search.FindAsync("Tokyo Skytree 東京都墨田區", new GeoPoint(35.71, 139.79));

        var request = _handler.Requests.Single();
        var body = JsonDocument.Parse(request.Body!).RootElement;
        Assert.Multiple(() =>
        {
            Assert.That(request.Uri, Is.EqualTo("https://places.googleapis.com/v1/places:searchText"));
            Assert.That(request.Headers["X-Goog-FieldMask"], Does.Contain("places.googleMapsUri"));
            Assert.That(body.GetProperty("textQuery").GetString(), Is.EqualTo("Tokyo Skytree 東京都墨田區"));
            Assert.That(body.GetProperty("pageSize").GetInt32(), Is.EqualTo(5));
            Assert.That(body.GetProperty("locationBias").GetProperty("circle").GetProperty("center").GetProperty("longitude").GetDouble(), Is.EqualTo(139.79));
            Assert.That(place!.Name, Is.EqualTo("淺草寺"));
        });
    }

    [Test]
    public async Task FindAsync_PicksTheNearestBranchOfAChain()
    {
        _handler.Respond(HttpStatusCode.OK, """
            { "places": [
              { "id": "central", "displayName": { "text": "添好運點心專門店 (中環)" }, "formattedAddress": "Central", "location": { "latitude": 22.285, "longitude": 114.158 }, "googleMapsUri": "https://maps.google.com/?cid=1" },
              { "id": "airport-mcd", "displayName": { "text": "麥當勞 (機場)" }, "formattedAddress": "Airport", "location": { "latitude": 22.309, "longitude": 113.917 }, "googleMapsUri": "https://maps.google.com/?cid=2" },
              { "id": "tung-chung", "displayName": { "text": "添好運 (東涌)" }, "formattedAddress": "Tung Chung", "location": { "latitude": 22.289, "longitude": 113.941 }, "googleMapsUri": "https://maps.google.com/?cid=3" }
            ] }
            """);

        var place = await _search.FindAsync("添好運, 香港四天", new GeoPoint(22.308, 113.918));

        Assert.That(place!.PlaceId, Is.EqualTo("tung-chung"));
    }

    [Test]
    public async Task FindNearestAsync_RanksByDistanceAndOnlyAcceptsTheSameName()
    {
        _handler.Respond(HttpStatusCode.OK, """
            { "places": [
              { "id": "airport-mcd", "displayName": { "text": "麥當勞 (機場)" }, "formattedAddress": "Airport", "location": { "latitude": 22.309, "longitude": 113.917 }, "googleMapsUri": "https://maps.google.com/?cid=2" },
              { "id": "tung-chung", "displayName": { "text": "添好運點心專門店" }, "formattedAddress": "Tung Chung", "location": { "latitude": 22.289, "longitude": 113.941 }, "googleMapsUri": "https://maps.google.com/?cid=3" }
            ] }
            """);

        var place = await _search.FindNearestAsync("添好運", new GeoPoint(22.308, 113.918));

        var body = JsonDocument.Parse(_handler.Requests.Single().Body!).RootElement;
        Assert.That(body.GetProperty("rankPreference").GetString(), Is.EqualTo("DISTANCE"));
        Assert.That(body.GetProperty("textQuery").GetString(), Is.EqualTo("添好運"));
        Assert.That(place!.PlaceId, Is.EqualTo("tung-chung"));
    }

    [Test]
    public async Task FindNearestAsync_WithoutTheSameName_FindsNothing()
    {
        _handler.Respond(HttpStatusCode.OK, """
            { "places": [
              { "id": "airport-mcd", "displayName": { "text": "麥當勞 (機場)" }, "formattedAddress": "Airport", "location": { "latitude": 22.309, "longitude": 113.917 }, "googleMapsUri": "https://maps.google.com/?cid=2" }
            ] }
            """);

        Assert.That(await _search.FindNearestAsync("添好運", new GeoPoint(22.308, 113.918)), Is.Null);
    }

    [Test]
    public async Task FindAsync_WithoutALocation_TakesTheBestMatch()
    {
        _handler.Respond(HttpStatusCode.OK, $$"""{ "places": [ {{DetailsBody}} ] }""");

        await _search.FindAsync("Senso-ji", null);

        var body = JsonDocument.Parse(_handler.Requests.Single().Body!).RootElement;
        Assert.That(body.GetProperty("pageSize").GetInt32(), Is.EqualTo(1));
    }

    [Test]
    public async Task FindAsync_WithNoResults_ReturnsNull()
    {
        _handler.Respond(HttpStatusCode.OK, "{}");

        Assert.That(await _search.FindAsync("nowhere", null), Is.Null);
    }

    private const string NearbyBody = """
        {
          "places": [
            {
              "id": "ChIJ-imahan",
              "displayName": { "text": "淺草今半" },
              "formattedAddress": "日本東京都台東區西淺草3丁目1-12",
              "location": { "latitude": 35.7135, "longitude": 139.7915 },
              "googleMapsUri": "https://maps.google.com/?cid=1",
              "rating": 4.5,
              "userRatingCount": 3200,
              "businessStatus": "OPERATIONAL",
              "regularOpeningHours": {
                "periods": [
                  { "open": { "day": 6, "hour": 11, "minute": 30 }, "close": { "day": 6, "hour": 21, "minute": 0 } }
                ]
              }
            },
            {
              "id": "ChIJ-closed-for-good",
              "displayName": { "text": "已歇業餐廳" },
              "location": { "latitude": 35.7136, "longitude": 139.7916 },
              "googleMapsUri": "https://maps.google.com/?cid=2",
              "businessStatus": "CLOSED_PERMANENTLY"
            },
            {
              "id": "ChIJ-always-open",
              "displayName": { "text": "二十四小時咖啡" },
              "location": { "latitude": 35.7137, "longitude": 139.7917 },
              "googleMapsUri": "https://maps.google.com/?cid=3",
              "regularOpeningHours": { "periods": [ { "open": { "day": 0, "hour": 0, "minute": 0 } } ] }
            },
            {
              "id": "ChIJ-no-location",
              "displayName": { "text": "沒有座標" },
              "googleMapsUri": "https://maps.google.com/?cid=4"
            }
          ]
        }
        """;

    [Test]
    public async Task SearchNearbyAsync_PostsTheTypesCircleAndFieldsForAlternatives()
    {
        _handler.Respond(HttpStatusCode.OK, NearbyBody);

        await _search.SearchNearbyAsync(new NearbySearch(
            new GeoPoint(35.7147, 139.7966),
            2_000,
            ["museum", "aquarium"],
            ["park"],
            20));

        var request = _handler.Requests.Single();
        var body = JsonDocument.Parse(request.Body!).RootElement;
        var circle = body.GetProperty("locationRestriction").GetProperty("circle");
        Assert.Multiple(() =>
        {
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
            Assert.That(request.Uri, Is.EqualTo("https://places.googleapis.com/v1/places:searchNearby"));
            Assert.That(request.Headers["X-Goog-Api-Key"], Is.EqualTo("test-key"));
            Assert.That(
                request.Headers["X-Goog-FieldMask"].Split(','),
                Is.SupersetOf(new[] { "places.id", "places.location", "places.rating", "places.userRatingCount", "places.regularOpeningHours.periods", "places.businessStatus" }));
            Assert.That(body.GetProperty("includedTypes").EnumerateArray().Select(type => type.GetString()), Is.EqualTo(new[] { "museum", "aquarium" }));
            Assert.That(body.GetProperty("excludedPrimaryTypes").EnumerateArray().Select(type => type.GetString()), Is.EqualTo(new[] { "park" }));
            Assert.That(body.GetProperty("maxResultCount").GetInt32(), Is.EqualTo(20));
            Assert.That(body.GetProperty("languageCode").GetString(), Is.EqualTo("zh-TW"));
            Assert.That(circle.GetProperty("center").GetProperty("latitude").GetDouble(), Is.EqualTo(35.7147));
            Assert.That(circle.GetProperty("radius").GetDouble(), Is.EqualTo(2_000));
        });
    }

    [Test]
    public async Task SearchNearbyAsync_WithoutExcludedTypes_OmitsThem()
    {
        _handler.Respond(HttpStatusCode.OK, "{}");

        var places = await _search.SearchNearbyAsync(new NearbySearch(new GeoPoint(35.7, 139.8), 2_000, ["restaurant"], [], 50));

        var body = JsonDocument.Parse(_handler.Requests.Single().Body!).RootElement;
        Assert.Multiple(() =>
        {
            Assert.That(places, Is.Empty);
            Assert.That(body.TryGetProperty("excludedPrimaryTypes", out _), Is.False);
            Assert.That(body.GetProperty("maxResultCount").GetInt32(), Is.EqualTo(20));
        });
    }

    [Test]
    public async Task SearchNearbyAsync_MapsOperationalPlacesWithRatingAndOpeningHours()
    {
        _handler.Respond(HttpStatusCode.OK, NearbyBody);

        var places = await _search.SearchNearbyAsync(new NearbySearch(new GeoPoint(35.7, 139.8), 2_000, ["restaurant"], [], 20));

        Assert.That(places.Select(place => place.Place.PlaceId), Is.EqualTo(new[] { "ChIJ-imahan", "ChIJ-always-open" }));
        var imahan = places[0];
        Assert.Multiple(() =>
        {
            Assert.That(imahan.Place.Name, Is.EqualTo("淺草今半"));
            Assert.That(imahan.Rating, Is.EqualTo(4.5));
            Assert.That(imahan.RatingCount, Is.EqualTo(3200));
            Assert.That(imahan.OpeningHours!.IsOpenThroughout(DayOfWeek.Saturday, new TimeOnly(12, 0), new TimeOnly(13, 0)), Is.True);
            Assert.That(imahan.OpeningHours.IsOpenThroughout(DayOfWeek.Friday, new TimeOnly(12, 0), new TimeOnly(13, 0)), Is.False);
            Assert.That(places[1].Rating, Is.Null);
            Assert.That(places[1].OpeningHours!.IsOpenThroughout(DayOfWeek.Wednesday, new TimeOnly(3, 0), new TimeOnly(4, 0)), Is.True);
        });
    }

    [Test]
    public void SearchNearbyAsync_WhenGoogleFails_ThrowsUnavailable()
    {
        _handler.Respond(HttpStatusCode.BadRequest, """{ "error": { "status": "INVALID_ARGUMENT" } }""");

        Assert.ThrowsAsync<ExternalServiceUnavailableException>(() =>
            _search.SearchNearbyAsync(new NearbySearch(new GeoPoint(35.7, 139.8), 2_000, ["restaurant"], [], 20)));
    }

    private sealed record RecordedRequest(HttpMethod Method, string Uri, Dictionary<string, string> Headers, string? Body);

    private sealed class StubHandler : HttpMessageHandler
    {
        private Func<HttpResponseMessage> _respond = () => new HttpResponseMessage(HttpStatusCode.NotFound);

        public List<RecordedRequest> Requests { get; } = [];

        public void Respond(HttpStatusCode status, string body) =>
            _respond = () => new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };

        public void Throw(Exception exception) => _respond = () => throw exception;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            var headers = request.Headers.ToDictionary(header => header.Key, header => string.Join(",", header.Value));
            Requests.Add(new RecordedRequest(request.Method, request.RequestUri!.ToString(), headers, body));
            return _respond();
        }
    }
}
