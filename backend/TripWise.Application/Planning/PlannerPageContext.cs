using System.Globalization;
using System.Text;
using TripWise.Application.Dtos;
using TripWise.Application.Services;
using TripWise.Domain;

namespace TripWise.Application.Planning;

public interface IPlannerPageContext
{
    Task<string> DescribeAsync(PlannerPage page, Guid? tripId, CancellationToken cancellationToken = default);
}

public class PlannerPageContext(
    ITripRepository repository,
    OverviewService overviewService,
    ChecklistService checklistService) : IPlannerPageContext
{
    public async Task<string> DescribeAsync(PlannerPage page, Guid? tripId, CancellationToken cancellationToken = default)
    {
        var text = new StringBuilder();
        text.AppendLine($"The traveller is on the {page} page of TripWise and may ask about what they see there. Answer questions directly from the data below; use tools only when they ask to change the plan.");

        switch (page)
        {
            case PlannerPage.Home or PlannerPage.Trips:
                await DescribeTripsAsync(text, page, cancellationToken);
                break;

            case PlannerPage.Itinerary:
                text.AppendLine("The itinerary page shows the activities day by day as a timeline, a board (one column per day) or a table, with the stay of each night, the cost of each activity converted to TWD and the daily total.");
                break;

            case PlannerPage.Overview when tripId is { } id:
                DescribeOverview(text, await overviewService.GetAsync(id, cancellationToken));
                break;

            case PlannerPage.Checklist when tripId is { } id:
                DescribeChecklist(text, await checklistService.GetAsync(id, cancellationToken));
                break;
        }

        return text.ToString();
    }

    private async Task DescribeTripsAsync(StringBuilder text, PlannerPage page, CancellationToken cancellationToken)
    {
        text.AppendLine(page == PlannerPage.Home
            ? "The home page shows the trip happening now, the next three trips and a link to all trips. New trips can be planned in this chat."
            : "The all trips page lists every trip by month with a search box. New trips can be planned in this chat.");

        var trips = await repository.GetAllAsync(cancellationToken);
        text.AppendLine(trips.Count == 0 ? "The traveller has no trips yet." : "Their trips:");

        foreach (var trip in trips)
        {
            var destination = trip.Destination is null ? string.Empty : $" in {trip.Destination.Name}";
            text.AppendLine($"- {trip.Name}{destination}, {trip.Period.Start:yyyy-MM-dd} to {trip.Period.End:yyyy-MM-dd} ({trip.Period.Days} days)");
        }
    }

    private static void DescribeOverview(StringBuilder text, TripOverviewDto overview)
    {
        text.AppendLine("The overview page explains where the money goes. All amounts are converted to TWD with the latest exchange rates.");
        text.AppendLine("Sections on the page:");
        text.AppendLine("- Key facts tiles: total spend with the average per day, number of activities and places, nights with a stay, and booking progress (booked or paid out of everything that needs booking).");
        text.AppendLine("- Spend by day: a stacked bar chart, one bar per day. Blue is activities, orange is the stay of that night. Clicking a bar opens that day.");
        text.AppendLine("- Needs attention: things to fix, such as activities or stays still to book, nights without a stay, empty days and open checklist items.");
        text.AppendLine("- By category: horizontal bars of activity spend per category (sightseeing, food, transport, shopping, experience, other).");
        text.AppendLine("- Activities vs stays: one bar split between activity and stay spend, with the amounts and shares, and the totals paid in each currency.");
        text.AppendLine("- Biggest expenses: the most expensive activities and stays.");
        text.AppendLine();
        text.AppendLine("Data on the page now:");
        text.AppendLine($"- {overview.Days} days, {overview.ActivityCount} activities at {overview.PlaceCount} places, {overview.NightsWithStay} of {overview.Nights} nights with a stay, checklist {overview.ChecklistDone}/{overview.ChecklistTotal} done.");

        if (!overview.RatesAvailable)
        {
            text.AppendLine("- Exchange rates are unavailable, so TWD totals are missing.");
        }

        text.AppendLine($"- Total {Twd(overview.TotalInTwd)}, activities {Twd(overview.ActivitiesInTwd)}, stays {Twd(overview.StaysInTwd)}, average per day {Twd(overview.AveragePerDayInTwd)}.");
        text.AppendLine($"- Booking: {overview.Booking.ToBook} to book, {overview.Booking.Booked} booked, {overview.Booking.Paid} paid.");
        text.AppendLine("- Spend by day: " + string.Join("; ", overview.SpendByDay.Select(day =>
            $"Day {day.DayNumber} ({day.Date:yyyy-MM-dd}) activities {Twd(day.ActivitiesInTwd)} + stay {Twd(day.StayInTwd)} = {Twd(day.TotalInTwd)}")));
        text.AppendLine("- By category: " + Joined(overview.SpendByCategory.Select(item =>
            $"{item.Category} {Twd(item.AmountInTwd)} ({item.ActivityCount} activities)")));
        text.AppendLine("- By currency: " + Joined(overview.SpendByCurrency.Select(item =>
            $"{item.Amount.ToString("N2", CultureInfo.InvariantCulture)} {item.Currency} (≈ {Twd(item.AmountInTwd)})")));
        text.AppendLine("- Biggest expenses: " + Joined(overview.TopExpenses.Select(expense =>
            $"{expense.Name} ({expense.Kind}, {expense.Date:yyyy-MM-dd}) {expense.Cost.Amount.ToString("N2", CultureInfo.InvariantCulture)} {expense.Cost.Currency}")));
        text.AppendLine("- Needs attention: " + Joined(overview.Attention.Select(item =>
            $"{item.Kind} {item.Date:yyyy-MM-dd}{(item.Name is null ? string.Empty : $" {item.Name}")}")));
    }

    private static void DescribeChecklist(StringBuilder text, ChecklistDto checklist)
    {
        text.AppendLine("The checklist page has the bookings that come from activities and stays marked to book, and the traveller's own items grouped by section, each with a done box.");
        text.AppendLine($"Done: {checklist.Done} of {checklist.Total}.");
        text.AppendLine("Bookings: " + Joined(checklist.Bookings.Select(booking =>
            $"{booking.Name} ({booking.Kind}, {booking.Date:yyyy-MM-dd}, {booking.BookingStatus}{(booking.Done ? ", done" : string.Empty)})")));

        foreach (var section in checklist.Items.GroupBy(item => item.Section))
        {
            text.AppendLine($"{section.Key}: " + Joined(section.OrderBy(item => item.Position).Select(item =>
                $"{item.Text}{(item.Done ? " (done)" : string.Empty)}{(item.DueDate is { } due ? $" due {due:yyyy-MM-dd}" : string.Empty)}")));
        }
    }

    private static string Twd(decimal? amount) =>
        amount is { } value ? $"NT${value.ToString("N0", CultureInfo.InvariantCulture)}" : "unknown";

    private static string Joined(IEnumerable<string> items)
    {
        var list = items.ToList();
        return list.Count == 0 ? "none" : string.Join("; ", list);
    }
}
