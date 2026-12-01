namespace TripWise.Application.Planning;

public class PlannerBudget(PlannerLimits limits, TimeProvider timeProvider)
{
    private readonly Lock _lock = new();
    private DateOnly _day;
    private int _used;

    public bool TryUse()
    {
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);

        lock (_lock)
        {
            if (today != _day)
            {
                _day = today;
                _used = 0;
            }

            if (_used >= limits.DailyModelCalls)
            {
                return false;
            }

            _used++;
            return true;
        }
    }
}
