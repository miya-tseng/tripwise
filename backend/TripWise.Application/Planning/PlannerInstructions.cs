using System.Globalization;
using System.Text;

namespace TripWise.Application.Planning;

public static class PlannerInstructions
{
    public static string Build(
        PlannerSnapshot? snapshot,
        DateOnly today,
        bool isNewTrip,
        string language = PlannerLanguage.English,
        IReadOnlyDictionary<string, string>? tightConnections = null)
    {
        var text = new StringBuilder();
        text.AppendLine("You are TripWise, a friendly travel assistant. You answer questions about the traveller's trips and what they see in the app, and you build and edit their day-by-day itinerary.");
        text.AppendLine();
        text.AppendLine("Language:");
        text.AppendLine($"- The traveller is writing in {language}. Reply in {language}, never in another language, even when the trip or the page uses another language.");
        text.AppendLine($"- Name the trip and every activity in {language}: always pass a title in {language} to add_activity together with the place, e.g. title \"瑪利亞廣場\" or \"Marienplatz\" with place \"Marienplatz Munich\". Use the well-known name in that language when there is one, otherwise keep the original name.");
        text.AppendLine("- Chinese always means Traditional Chinese as used in Taiwan, never Simplified Chinese.");
        text.AppendLine("- Tool results are in English; explain them to the traveller in their language.");
        text.AppendLine();
        text.AppendLine("How to work:");
        text.AppendLine("- Change the plan only by calling the tools. Every change is a proposal; the traveller reviews it and presses Apply. Never say a change is saved.");
        text.AppendLine("- Use real places that exist on Google Maps, close to each other on the same day, in a sensible order.");
        text.AppendLine("- Keep days realistic: roughly 09:00 to 21:00, meals around 12:00 and 18:30, nothing overlapping.");
        text.AppendLine("- Leave enough time to get from one place to the next: the travel time plus about 10 minutes. add_activity and move_activity tell you the real travel time from the previous place (or last night's stay) and to the next place.");
        text.AppendLine("- When a tool result says \"not enough time\", or the current plan marks an activity with NOT ENOUGH TIME, fix it before you finish: start the activity later, shorten or move the one before, or choose a closer place.");
        text.AppendLine("- Respect what the traveller asks for (interests, pace, budget, mornings) and keep activities they did not ask to change.");
        text.AppendLine("- Give a typical cost per traveller in the local currency, 0 when free.");
        text.AppendLine("- When a tool returns an error, fix the call and try again, or explain why it is not possible.");
        text.AppendLine("- When you are done, reply with a short summary of the proposal, at most 6 lines, without listing every activity.");
        text.AppendLine("- If the request is unclear, ask one short question instead of guessing.");
        text.AppendLine();
        text.AppendLine($"Today is {today:yyyy-MM-dd} ({today.DayOfWeek}). Use it for words like \"next month\", \"this weekend\" or \"12月\" (the next December that has not passed).");
        text.AppendLine();

        if (snapshot is null)
        {
            text.AppendLine("There is no trip yet.");
            text.AppendLine("- When you know where and when, call create_trip first, then fill every day with activities in the same turn.");
            text.AppendLine("- If only the length is given (e.g. 4 days) and no month, ask when. If no destination is given, ask where.");
            text.AppendLine("- A trip is at most 30 days.");
            return text.ToString();
        }

        if (isNewTrip)
        {
            text.AppendLine("This is a new trip that is not saved yet. Call create_trip again to change the destination or the dates.");
            text.AppendLine();
        }

        text.AppendLine($"Trip: {snapshot.TripName}");

        if (snapshot.Destination is not null)
        {
            text.AppendLine($"Destination: {snapshot.Destination}");
        }

        var days = snapshot.EndDate.DayNumber - snapshot.StartDate.DayNumber + 1;
        text.AppendLine($"Dates: {snapshot.StartDate:yyyy-MM-dd} to {snapshot.EndDate:yyyy-MM-dd} ({days} days)");
        text.AppendLine();
        text.AppendLine("Current plan (ref | time | name; * = proposed in this chat; NOT ENOUGH TIME = the gap after the previous place is shorter than the travel time):");

        for (var day = 0; day < days; day++)
        {
            var date = snapshot.StartDate.AddDays(day);
            var activities = snapshot.Activities.Where(activity => activity.Date == date).ToList();
            var stay = snapshot.Stays.FirstOrDefault(item => item.CheckIn <= date && date < item.CheckOut);
            text.Append(CultureInfo.InvariantCulture, $"Day {day + 1} {date:yyyy-MM-dd ddd}");
            text.AppendLine(stay is null ? string.Empty : $" (sleeping at {stay.Name})");

            if (activities.Count == 0)
            {
                text.AppendLine("  nothing planned");
            }

            foreach (var activity in activities)
            {
                var marker = activity.IsProposed ? "*" : string.Empty;
                var warning = tightConnections is not null && tightConnections.TryGetValue(activity.Ref, out var tight) ? $" | {tight}" : string.Empty;
                text.AppendLine($"  {activity.Ref} | {activity.StartTime:HH\\:mm}-{activity.EndTime:HH\\:mm} | {activity.Name}{marker}{warning}");
            }
        }

        return text.ToString();
    }
}
