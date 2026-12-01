using TripWise.Application.Planning;

namespace TripWise.UnitTests.Planning;

public class PlannerBudgetTests
{
    private sealed class MovableClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private MovableClock _clock = null!;
    private PlannerBudget _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _clock = new MovableClock(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));
        _sut = new PlannerBudget(new PlannerLimits { DailyModelCalls = 2 }, _clock);
    }

    [Test]
    public void TryUse_AllowsCallsUntilTheDailyLimit()
    {
        Assert.That(new[] { _sut.TryUse(), _sut.TryUse(), _sut.TryUse() }, Is.EqualTo(new[] { true, true, false }));
    }

    [Test]
    public void TryUse_StartsAgainOnTheNextDay()
    {
        _sut.TryUse();
        _sut.TryUse();

        _clock.Now = _clock.Now.AddDays(1);

        Assert.That(_sut.TryUse(), Is.True);
    }

    [Test]
    public void TryUse_NeverAllowsCallsWhenTheLimitIsZero()
    {
        var sut = new PlannerBudget(new PlannerLimits { DailyModelCalls = 0 }, _clock);

        Assert.That(sut.TryUse(), Is.False);
    }
}
