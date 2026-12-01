namespace TripWise.Application.Places;

public sealed record WeeklyTime(DayOfWeek Day, TimeOnly Time)
{
    public const int MinutesPerWeek = 7 * 24 * 60;

    public int MinutesIntoWeek => (int)Day * 24 * 60 + Time.Hour * 60 + Time.Minute;
}

public sealed record OpeningPeriod(WeeklyTime Open, WeeklyTime? Close);

public sealed record OpeningHours(IReadOnlyList<OpeningPeriod> Periods)
{
    public bool IsOpenThroughout(DayOfWeek day, TimeOnly start, TimeOnly end)
    {
        var from = new WeeklyTime(day, start).MinutesIntoWeek;
        var to = from + (int)(end - start).TotalMinutes;

        return Periods.Any(period => Covers(period, from, to));
    }

    private static bool Covers(OpeningPeriod period, int from, int to)
    {
        if (period.Close is null)
        {
            return true;
        }

        var opens = period.Open.MinutesIntoWeek;
        var closes = period.Close.MinutesIntoWeek;

        if (closes <= opens)
        {
            closes += WeeklyTime.MinutesPerWeek;
        }

        return (opens <= from && to <= closes)
            || (opens <= from + WeeklyTime.MinutesPerWeek && to + WeeklyTime.MinutesPerWeek <= closes);
    }
}
