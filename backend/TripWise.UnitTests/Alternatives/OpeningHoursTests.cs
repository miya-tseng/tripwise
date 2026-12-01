using TripWise.Application.Places;

namespace TripWise.UnitTests.Alternatives;

public class OpeningHoursTests
{
    private static OpeningPeriod Period(DayOfWeek openDay, string opens, DayOfWeek closeDay, string closes) =>
        new(new WeeklyTime(openDay, TimeOnly.Parse(opens)), new WeeklyTime(closeDay, TimeOnly.Parse(closes)));

    private static bool IsOpen(OpeningHours hours, DayOfWeek day, string start, string end) =>
        hours.IsOpenThroughout(day, TimeOnly.Parse(start), TimeOnly.Parse(end));

    [TestCase("12:00", "13:00", true)]
    [TestCase("11:00", "12:00", true)]
    [TestCase("20:00", "21:00", true)]
    [TestCase("10:30", "11:30", false)]
    [TestCase("20:30", "21:30", false)]
    [TestCase("08:00", "09:00", false)]
    public void IsOpenThroughout_WithinOneDay(string start, string end, bool open)
    {
        var hours = new OpeningHours([Period(DayOfWeek.Monday, "11:00", DayOfWeek.Monday, "21:00")]);

        Assert.That(IsOpen(hours, DayOfWeek.Monday, start, end), Is.EqualTo(open));
    }

    [Test]
    public void IsOpenThroughout_OnAnotherDay_IsClosed()
    {
        var hours = new OpeningHours([Period(DayOfWeek.Monday, "11:00", DayOfWeek.Monday, "21:00")]);

        Assert.That(IsOpen(hours, DayOfWeek.Tuesday, "12:00", "13:00"), Is.False);
    }

    [TestCase(DayOfWeek.Friday, "22:00", "23:30", true)]
    [TestCase(DayOfWeek.Saturday, "01:00", "01:45", true)]
    [TestCase(DayOfWeek.Saturday, "01:30", "02:30", false)]
    public void IsOpenThroughout_PastMidnight(DayOfWeek day, string start, string end, bool open)
    {
        var hours = new OpeningHours([Period(DayOfWeek.Friday, "18:00", DayOfWeek.Saturday, "02:00")]);

        Assert.That(IsOpen(hours, day, start, end), Is.EqualTo(open));
    }

    [TestCase(DayOfWeek.Saturday, "23:00", "23:59", true)]
    [TestCase(DayOfWeek.Sunday, "00:30", "01:30", true)]
    [TestCase(DayOfWeek.Sunday, "02:30", "03:00", false)]
    public void IsOpenThroughout_AcrossTheEndOfTheWeek(DayOfWeek day, string start, string end, bool open)
    {
        var hours = new OpeningHours([Period(DayOfWeek.Saturday, "18:00", DayOfWeek.Sunday, "02:00")]);

        Assert.That(IsOpen(hours, day, start, end), Is.EqualTo(open));
    }

    [Test]
    public void IsOpenThroughout_WithoutClosingTime_IsAlwaysOpen()
    {
        var hours = new OpeningHours([new OpeningPeriod(new WeeklyTime(DayOfWeek.Sunday, TimeOnly.MinValue), null)]);

        Assert.That(IsOpen(hours, DayOfWeek.Wednesday, "03:00", "04:00"), Is.True);
    }

    [Test]
    public void IsOpenThroughout_WithALunchBreak_NeedsOnePeriodForTheWholeSlot()
    {
        var hours = new OpeningHours(
        [
            Period(DayOfWeek.Monday, "11:00", DayOfWeek.Monday, "14:00"),
            Period(DayOfWeek.Monday, "17:00", DayOfWeek.Monday, "22:00"),
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(IsOpen(hours, DayOfWeek.Monday, "12:00", "13:00"), Is.True);
            Assert.That(IsOpen(hours, DayOfWeek.Monday, "18:00", "20:00"), Is.True);
            Assert.That(IsOpen(hours, DayOfWeek.Monday, "13:30", "17:30"), Is.False);
        });
    }
}
