using System.Globalization;
using System.Text.Json;
using TripWise.Application.Currencies;
using TripWise.Application.Dtos;
using TripWise.Application.Mappings;
using TripWise.Application.Places;
using TripWise.Domain;

namespace TripWise.Application.Planning;

public sealed class PlannerTools(IPlaceSearch placeSearch, PlannerTravel travel)
{
    public const string CreateTrip = "create_trip";
    public const string AddActivity = "add_activity";
    public const string MoveActivity = "move_activity";
    public const string RemoveActivity = "remove_activity";

    private static readonly string[] Categories = Enum.GetNames<ActivityCategory>();

    public static readonly PlannerTool CreateTripDefinition = new(
        CreateTrip,
        "Propose the new trip: where and when. Call it again to change the destination or the dates; proposed activities are kept when they still fit.",
        [
            new("destination", PlannerParameterType.String, "City or region to visit, e.g. \"Kyoto\"."),
            new("start_date", PlannerParameterType.String, "First day, YYYY-MM-DD."),
            new("end_date", PlannerParameterType.String, "Last day, YYYY-MM-DD. At most 30 days after the first day."),
            new("name", PlannerParameterType.String, "Short trip name in the traveller's language. Defaults to the destination.", Required: false),
        ]);

    public static IReadOnlyList<PlannerTool> DefinitionsFor(PlannerSession session) =>
        session.IsNewTrip ? [CreateTripDefinition, .. Definitions] : Definitions;

    public static readonly IReadOnlyList<PlannerTool> Definitions =
    [
        new(
            AddActivity,
            "Propose a new activity. Use place for anything that exists on Google Maps; it is searched near the trip. Leave place out for things like free time or packing.",
            [
                new("place", PlannerParameterType.String, "Real place to search on Google Maps, with the area, e.g. \"Senso-ji Asakusa\".", Required: false),
                new("title", PlannerParameterType.String, "Title of the activity. Required when there is no place; optional otherwise.", Required: false),
                new("date", PlannerParameterType.String, "Day of the activity, YYYY-MM-DD, within the trip dates."),
                new("start_time", PlannerParameterType.String, "Start time, HH:mm (24 hours)."),
                new("end_time", PlannerParameterType.String, "End time, HH:mm (24 hours), later than start_time."),
                new("category", PlannerParameterType.String, "Kind of activity.", Values: Categories),
                new("cost", PlannerParameterType.Number, "Expected cost per traveller, 0 when free.", Required: false),
                new("currency", PlannerParameterType.String, "ISO currency code of the cost, e.g. JPY or TWD.", Required: false),
            ]),
        new(
            MoveActivity,
            "Propose moving an activity to another day or start time. The duration stays the same.",
            [
                new("ref", PlannerParameterType.String, "Ref of the activity from the plan, e.g. an id or new-2."),
                new("date", PlannerParameterType.String, "New day, YYYY-MM-DD."),
                new("start_time", PlannerParameterType.String, "New start time, HH:mm."),
            ]),
        new(
            RemoveActivity,
            "Propose removing an activity from the plan.",
            [
                new("ref", PlannerParameterType.String, "Ref of the activity from the plan."),
            ]),
    ];

    public async Task<PlannerToolResult> RunAsync(
        PlannerToolCall call,
        PlannerSession session,
        ExchangeRates? rates,
        CancellationToken cancellationToken)
    {
        try
        {
            var message = call.Name switch
            {
                CreateTrip => await CreateTripAsync(call.Arguments, session, cancellationToken),
                AddActivity => await AddAsync(call.Arguments, session.RequireDraft(), session.Near, rates, cancellationToken),
                MoveActivity => await MoveAsync(call.Arguments, session.RequireDraft(), cancellationToken),
                RemoveActivity => Remove(call.Arguments, session.RequireDraft()),
                _ => throw new DomainException($"Unknown tool {call.Name}."),
            };

            return new PlannerToolResult(call.Id, call.Name, true, message);
        }
        catch (DomainException exception)
        {
            return new PlannerToolResult(call.Id, call.Name, false, exception.Message);
        }
    }

    private async Task<string> CreateTripAsync(
        IReadOnlyDictionary<string, JsonElement> arguments,
        PlannerSession session,
        CancellationToken cancellationToken)
    {
        if (!session.IsNewTrip)
        {
            throw new DomainException("This chat already belongs to a trip.");
        }

        var destinationQuery = RequiredString(arguments, "destination");
        var startDate = RequiredDate(arguments, "start_date");
        var endDate = RequiredDate(arguments, "end_date");
        var destination = await FindDestinationAsync(destinationQuery, cancellationToken);
        var name = OptionalString(arguments, "name") ?? destination?.Name ?? destinationQuery;

        var trip = session.ProposeTrip(new PlanTripDto
        {
            Name = name,
            Destination = destination?.ToDto(),
            StartDate = startDate,
            EndDate = endDate,
        });

        var dates = $"{trip.StartDate:yyyy-MM-dd} to {trip.EndDate:yyyy-MM-dd}";

        return destination is null
            ? $"Proposed the trip \"{trip.Name}\", {dates}. \"{destinationQuery}\" was not found on the map, so the trip has no map location; places that cannot be found can be added without a place."
            : $"Proposed the trip \"{trip.Name}\" to {destination.Name}, {dates}.";
    }

    private async Task<Place?> FindDestinationAsync(string query, CancellationToken cancellationToken)
    {
        var suggestions = await placeSearch.AutocompleteAsync(query, null, null, PlaceSearchKind.Destination, cancellationToken);
        var first = suggestions.FirstOrDefault();

        return first is null ? null : await placeSearch.GetDetailsAsync(first.PlaceId, null, cancellationToken);
    }

    private async Task<string> AddAsync(
        IReadOnlyDictionary<string, JsonElement> arguments,
        PlanDraft draft,
        GeoPoint? near,
        ExchangeRates? rates,
        CancellationToken cancellationToken)
    {
        var placeQuery = OptionalString(arguments, "place");
        var title = OptionalString(arguments, "title") ?? string.Empty;
        Place? place = null;

        if (placeQuery is not null)
        {
            place = await placeSearch.FindAsync(placeQuery, near, cancellationToken);

            if (place is null && title.Length == 0)
            {
                title = placeQuery.Split(',')[0].Trim();
            }
        }
        else if (title.Length == 0)
        {
            throw new DomainException("Give a place or a title.");
        }

        var date = RequiredDate(arguments, "date");
        var timeSlot = new TimeSlot(RequiredTime(arguments, "start_time"), RequiredTime(arguments, "end_time"));
        var category = Category(arguments);
        var cost = CostMapping.ToCost(
            OptionalDecimal(arguments, "cost") ?? 0m,
            OptionalString(arguments, "currency")?.ToUpperInvariant(),
            rates)!;

        var added = draft.Add(title, place, date, timeSlot, category, cost);
        var where = place is not null
            ? $" at {place.Name}, {place.Address}"
            : placeQuery is not null ? $" without a map location (\"{placeQuery}\" was not found on the map)" : string.Empty;

        return await WithTravelAsync($"Proposed {added.Ref}: \"{added.Name}\"{where} on {Describe(added)}.", draft, added, cancellationToken);
    }

    private async Task<string> MoveAsync(IReadOnlyDictionary<string, JsonElement> arguments, PlanDraft draft, CancellationToken cancellationToken)
    {
        var moved = draft.Move(
            RequiredString(arguments, "ref"),
            RequiredDate(arguments, "date"),
            RequiredTime(arguments, "start_time"));

        return await WithTravelAsync($"Proposed moving \"{moved.Name}\" to {Describe(moved)}.", draft, moved, cancellationToken);
    }

    private async Task<string> WithTravelAsync(string message, PlanDraft draft, PlannedActivity activity, CancellationToken cancellationToken)
    {
        var travelText = await travel.DescribeAsync(draft, activity, cancellationToken);
        return travelText.Length == 0 ? message : $"{message} {travelText}";
    }

    private static string Remove(IReadOnlyDictionary<string, JsonElement> arguments, PlanDraft draft)
    {
        var name = draft.Remove(RequiredString(arguments, "ref"));
        return $"Proposed removing \"{name}\".";
    }

    private static string Describe(PlannedActivity activity) =>
        $"{activity.Date:yyyy-MM-dd} {activity.StartTime:HH\\:mm}-{activity.EndTime:HH\\:mm}";

    private static ActivityCategory Category(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var value = OptionalString(arguments, "category");

        if (value is null)
        {
            return ActivityCategory.Other;
        }

        return Enum.TryParse<ActivityCategory>(value, ignoreCase: true, out var category) && Enum.IsDefined(category)
            ? category
            : throw new DomainException($"Category must be one of {string.Join(", ", Categories)}.");
    }

    private static string RequiredString(IReadOnlyDictionary<string, JsonElement> arguments, string name) =>
        OptionalString(arguments, name) ?? throw new DomainException($"{name} is required.");

    private static string? OptionalString(IReadOnlyDictionary<string, JsonElement> arguments, string name)
    {
        if (!arguments.TryGetValue(name, out var value) || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        var text = value.ValueKind == JsonValueKind.String ? value.GetString() : value.GetRawText();
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    private static decimal? OptionalDecimal(IReadOnlyDictionary<string, JsonElement> arguments, string name)
    {
        var text = OptionalString(arguments, name);

        if (text is null)
        {
            return null;
        }

        return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount)
            ? decimal.Round(amount, Money.DecimalPlaces)
            : throw new DomainException($"{name} must be a number.");
    }

    private static DateOnly RequiredDate(IReadOnlyDictionary<string, JsonElement> arguments, string name) =>
        DateOnly.TryParseExact(RequiredString(arguments, name), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : throw new DomainException($"{name} must be a date like 2026-12-01.");

    private static TimeOnly RequiredTime(IReadOnlyDictionary<string, JsonElement> arguments, string name) =>
        TimeOnly.TryParseExact(RequiredString(arguments, name), ["HH:mm", "H:mm", "HH:mm:ss"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
            ? time
            : throw new DomainException($"{name} must be a time like 09:30.");
}
