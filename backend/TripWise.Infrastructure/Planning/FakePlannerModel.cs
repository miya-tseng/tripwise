using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using TripWise.Application.Dtos;
using TripWise.Application.Planning;
using TripWise.Domain;
using TripWise.Infrastructure.Places;

namespace TripWise.Infrastructure.Planning;

public partial class FakePlannerModel(TimeProvider timeProvider) : IPlannerModel
{
    public const string HelpReply = "Tell me which places you would like to visit, for example \"Add Senso-ji on day 1\" or \"Plan my trip\".";
    public const string HelpReplyChinese = "告訴我想去哪裡、想加哪些地方，例如「把 Senso-ji 加到第 1 天」或「幫我排行程」。";
    public const string AskWhereReply = "Where would you like to go? Tell me the city and the dates, for example \"Kyoto for 4 days from 2026-12-10\".";
    public const string AskWhereReplyChinese = "想去哪裡玩呢？告訴我城市和日期，例如「12 月 10 日去京都玩 4 天」。";
    public const string AskWhenReply = "When would you like to go? Tell me the dates, for example \"from 2026-12-10 for 4 days\".";
    public const string AskWhenReplyChinese = "什麼時候出發呢？告訴我日期，例如「2026-12-10 出發，玩 4 天」。";

    private static readonly TimeOnly DayStart = new(9, 0);
    private static readonly TimeSpan Duration = TimeSpan.FromMinutes(90);
    private static readonly TimeSpan Gap = TimeSpan.FromMinutes(30);
    private const int PlacesPerDay = 2;
    private const int DefaultTripDays = 3;

    private static readonly Dictionary<string, string> ChineseNames = new()
    {
        ["淺草寺"] = "Senso-ji",
        ["晴空塔"] = "Tokyo Skytree",
        ["澀谷"] = "Shibuya Sky",
        ["築地"] = "Tsukiji Outer Market",
        ["上野公園"] = "Ueno Park",
        ["明治神宮"] = "Meiji Jingu",
        ["東京鐵塔"] = "Tokyo Tower",
        ["伏見稻荷"] = "Fushimi Inari Taisha",
        ["清水寺"] = "Kiyomizu-dera",
        ["台北101"] = "Taipei 101",
        ["九份"] = "Jiufen Old Street",
        ["東京"] = "Tokyo",
        ["京都"] = "Kyoto",
        ["大阪"] = "Osaka",
        ["台北"] = "Taipei",
        ["臺北"] = "Taipei",
        ["首爾"] = "Seoul",
        ["曼谷"] = "Bangkok",
    };

    public Task<PlannerModelTurn> NextAsync(PlannerPrompt prompt, CancellationToken cancellationToken = default)
    {
        var chinese = prompt.Messages.OfType<UserMessage>().LastOrDefault() is { } latest
            && PlannerLanguage.IsChinese(latest.Text);
        var turn = prompt.Messages[^1] switch
        {
            ToolResults results => AfterTools(results.Results, prompt, chinese),
            UserMessage user => Respond(Translate(user.Text), prompt, chinese),
            _ => PlannerModelTurn.Reply(chinese ? HelpReplyChinese : HelpReply),
        };

        return Task.FromResult(turn);
    }

    private PlannerModelTurn Respond(string text, PlannerPrompt prompt, bool chinese)
    {
        if (prompt.Snapshot is not { } snapshot)
        {
            return ProposeTrip(text, prompt.Page, chinese);
        }

        var calls = Removals(text, snapshot)
            .Concat(Moves(text, snapshot))
            .ToList();

        if (calls.Count == 0)
        {
            calls.AddRange(Additions(text, snapshot));
        }

        if (calls.Count > 0)
        {
            return Numbered(calls);
        }

        return PlannerModelTurn.Reply(QuestionPattern().IsMatch(text)
            ? ExplainPage(prompt.Page, chinese)
            : chinese ? HelpReplyChinese : HelpReply);
    }

    private PlannerModelTurn ProposeTrip(string text, PlannerPage page, bool chinese)
    {
        var destination = FakePlaceSearch.Destinations.FirstOrDefault(place => Mentions(text, place.Name));

        if (destination is null && QuestionPattern().IsMatch(text))
        {
            return PlannerModelTurn.Reply(ExplainPage(page, chinese));
        }

        if (destination is null)
        {
            return PlannerModelTurn.Reply(chinese ? AskWhereReplyChinese : AskWhereReply);
        }

        var dates = DatePattern().Matches(text).Select(match => DateOnly.Parse(match.Value, CultureInfo.InvariantCulture)).ToList();
        var daysMatch = DaysPattern().Match(text);
        var days = daysMatch.Success ? int.Parse(daysMatch.Groups["days"].Value, CultureInfo.InvariantCulture) : DefaultTripDays;

        if (dates.Count == 0 && !daysMatch.Success)
        {
            return PlannerModelTurn.Reply(chinese ? AskWhenReplyChinese : AskWhenReply);
        }

        var start = dates.Count > 0 ? dates[0] : DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime).AddDays(30);
        var end = dates.Count > 1 ? dates[1] : start.AddDays(days - 1);

        return Numbered([Call(PlannerTools.CreateTrip, new Dictionary<string, object>
        {
            ["destination"] = destination.Name,
            ["start_date"] = $"{start:yyyy-MM-dd}",
            ["end_date"] = $"{end:yyyy-MM-dd}",
        })]);
    }

    private static PlannerModelTurn AfterTools(IReadOnlyList<PlannerToolResult> results, PlannerPrompt prompt, bool chinese)
    {
        var tripCreated = results.Any(result => result.Name == PlannerTools.CreateTrip && result.Succeeded);

        if (tripCreated && prompt.Snapshot is { } snapshot)
        {
            var calls = PlanWholeTrip(snapshot).ToList();

            if (calls.Count > 0)
            {
                return Numbered(calls);
            }
        }

        return PlannerModelTurn.Reply(Summary(results, chinese));
    }

    private static PlannerModelTurn Numbered(IEnumerable<PlannerToolCall> calls) =>
        PlannerModelTurn.Call(calls.Select((call, index) => call with { Id = $"call-{index + 1}" }).ToArray());

    private static IEnumerable<PlannerToolCall> Removals(string text, PlannerSnapshot snapshot)
    {
        var match = RemovePattern().Match(text);

        if (!match.Success)
        {
            return [];
        }

        return snapshot.Activities
            .Where(activity => Mentions(match.Groups["what"].Value, activity.Name))
            .Select(activity => Call(PlannerTools.RemoveActivity, new Dictionary<string, object> { ["ref"] = activity.Ref }));
    }

    private static IEnumerable<PlannerToolCall> Moves(string text, PlannerSnapshot snapshot)
    {
        var match = MovePattern().Match(text);

        if (!match.Success)
        {
            return [];
        }

        var day = int.Parse(match.Groups["day"].Value, CultureInfo.InvariantCulture);

        return snapshot.Activities
            .Where(activity => Mentions(match.Groups["what"].Value, activity.Name))
            .Take(1)
            .Select(activity => Call(PlannerTools.MoveActivity, new Dictionary<string, object>
            {
                ["ref"] = activity.Ref,
                ["date"] = Date(snapshot, day),
                ["start_time"] = match.Groups["time"].Success ? match.Groups["time"].Value : $"{activity.StartTime:HH\\:mm}",
            }));
    }

    private static IEnumerable<PlannerToolCall> Additions(string text, PlannerSnapshot snapshot)
    {
        var named = FakePlaceSearch.Places.Where(place => Mentions(text, place.Name)).ToList();
        var dayMatch = DayPattern().Match(text);
        var firstDay = dayMatch.Success ? int.Parse(dayMatch.Groups["day"].Value, CultureInfo.InvariantCulture) : 1;

        if (named.Count > 0)
        {
            return Schedule(named, snapshot, firstDay, named.Count);
        }

        return PlanPattern().IsMatch(text) ? PlanWholeTrip(snapshot) : [];
    }

    private static IEnumerable<PlannerToolCall> PlanWholeTrip(PlannerSnapshot snapshot)
    {
        var area = snapshot.Destination ?? snapshot.TripName;
        var days = snapshot.EndDate.DayNumber - snapshot.StartDate.DayNumber + 1;
        var places = FakePlaceSearch.Places
            .Where(place => IsIn(place, area))
            .Where(place => snapshot.Activities.All(activity => activity.Name != place.Name))
            .Take(days * PlacesPerDay)
            .ToList();

        return Schedule(places, snapshot, 1, PlacesPerDay);
    }

    private static IEnumerable<PlannerToolCall> Schedule(
        IReadOnlyList<Place> places,
        PlannerSnapshot snapshot,
        int firstDay,
        int perDay)
    {
        var lastDay = snapshot.EndDate.DayNumber - snapshot.StartDate.DayNumber + 1;

        for (var index = 0; index < places.Count; index++)
        {
            var day = Math.Min(firstDay + index / perDay, lastDay);
            var date = snapshot.StartDate.AddDays(day - 1);
            var start = NextFreeStart(snapshot, date, index % perDay);

            yield return Call(PlannerTools.AddActivity, new Dictionary<string, object>
            {
                ["place"] = places[index].Name,
                ["date"] = Date(snapshot, day),
                ["start_time"] = $"{start:HH\\:mm}",
                ["end_time"] = $"{start.Add(Duration):HH\\:mm}",
                ["category"] = nameof(ActivityCategory.Sightseeing),
                ["cost"] = 0,
            });
        }
    }

    private static TimeOnly NextFreeStart(PlannerSnapshot snapshot, DateOnly date, int slot)
    {
        var lastEnd = snapshot.Activities
            .Where(activity => activity.Date == date)
            .Select(activity => activity.EndTime)
            .DefaultIfEmpty(DayStart.Add(-Gap))
            .Max();
        var first = lastEnd.Add(Gap) < DayStart ? DayStart : lastEnd.Add(Gap);

        return first.Add((Duration + Gap) * slot);
    }

    private static string Summary(IReadOnlyList<PlannerToolResult> results, bool chinese)
    {
        var proposed = results.Count(result => result.Succeeded);
        var failure = results.FirstOrDefault(result => !result.Succeeded);

        if (proposed == 0)
        {
            return chinese ? $"沒辦法這樣改：{failure?.Message}" : $"I could not change the plan: {failure?.Message}";
        }

        if (chinese)
        {
            var summary = $"我提議了 {proposed} 項變更，確認後按下方按鈕套用。";
            return failure is null ? summary : $"{summary}有些沒排進去：{failure.Message}";
        }

        var english = $"I proposed {proposed} {(proposed == 1 ? "change" : "changes")}. Review them and press Apply.";
        return failure is null ? english : $"{english} Some did not fit: {failure.Message}";
    }

    public static string ExplainPage(PlannerPage page, bool chinese) => (page, chinese) switch
    {
        (PlannerPage.Overview, false) => "This page shows where the money goes. The tiles sum up the trip, the spend by day chart stacks activities (blue) and the stay (orange) for each day, and the other cards break the spend down by category, by currency and by the biggest expenses.",
        (PlannerPage.Overview, true) => "這頁是花費總覽。上方卡片是整趟的重點數字；「Spend by day」每天一根長條，藍色是活動、橘色是當晚住宿；其他卡片依類別、幣別和最大筆支出拆開來看。",
        (PlannerPage.Checklist, false) => "This page is your checklist: bookings that come from activities and stays still to book, and your own items to pack or do, each with a done box.",
        (PlannerPage.Checklist, true) => "這頁是待辦清單：上面是行程裡還要訂的活動和住宿，下面是你自己加的要帶、要做的事，做完就打勾。",
        (PlannerPage.Itinerary, false) => "This page is your itinerary, day by day, as a timeline, a board or a table, with the stay of each night and the daily cost.",
        (PlannerPage.Itinerary, true) => "這頁是每天的行程，可以切換時間軸、看板或表格，也會顯示每晚的住宿和每天的花費。",
        (_, false) => "This page lists your trips. Tell me where and when you want to go and I will plan a new trip.",
        (_, true) => "這頁列出你的所有行程。告訴我想去哪裡、什麼時候，我可以幫你規劃新的行程。",
    };

    private static string Translate(string text) =>
        ChineseNames.Aggregate(text, (current, pair) => current.Replace(pair.Key, $" {pair.Value} ", StringComparison.Ordinal));

    private static PlannerToolCall Call(string name, Dictionary<string, object> arguments) =>
        new(string.Empty, name, arguments.ToDictionary(pair => pair.Key, pair => JsonSerializer.SerializeToElement(pair.Value)));

    private static string Date(PlannerSnapshot snapshot, int day) =>
        $"{snapshot.StartDate.AddDays(day - 1):yyyy-MM-dd}";

    private static bool IsIn(Place place, string area)
    {
        var parts = place.Address.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var city = parts.Length >= 2 ? parts[^2] : place.Address;

        return Mentions(area, city);
    }

    private static bool Mentions(string text, string name) =>
        text.Contains(name, StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"(?:\bremove|\bdelete|刪除|移除|拿掉)\s*(?<what>.+)", RegexOptions.IgnoreCase)]
    private static partial Regex RemovePattern();

    [GeneratedRegex(@"(?:\bmove\s+(?<what>.+?)\s+to|把(?<what>.+?)(?:移|改)到)\s*(?:day\s*|第\s*)(?<day>\d+)\s*天?(?:\s*(?:at\s*)?(?<time>\d{1,2}:\d{2}))?", RegexOptions.IgnoreCase)]
    private static partial Regex MovePattern();

    [GeneratedRegex(@"(?:\bday\s*|第\s*)(?<day>\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex DayPattern();

    [GeneratedRegex(@"\b(?:plan|itinerary)\b|排|規劃|行程", RegexOptions.IgnoreCase)]
    private static partial Regex PlanPattern();

    [GeneratedRegex(@"[?？]|什麼|意思|怎麼|為什麼|\b(?:what|mean|how|why)\b", RegexOptions.IgnoreCase)]
    private static partial Regex QuestionPattern();

    [GeneratedRegex(@"\d{4}-\d{2}-\d{2}")]
    private static partial Regex DatePattern();

    [GeneratedRegex(@"(?<days>\d+)\s*(?:天|days?\b)", RegexOptions.IgnoreCase)]
    private static partial Regex DaysPattern();
}
