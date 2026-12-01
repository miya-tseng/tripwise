using TripWise.Application.Dtos;
using TripWise.Application.Mappings;
using TripWise.Domain;

namespace TripWise.Application.Planning;

public sealed class PlanDraft
{
    public const string NewRefPrefix = "new-";
    public const int MaxChanges = 60;

    private readonly Trip _trip;
    private List<PlanChangeDto> _changes = [];
    private Dictionary<string, Activity> _activitiesByRef = [];
    private int _nextNumber = 1;

    public PlanDraft(Trip trip, IEnumerable<PlanChangeDto> pending)
    {
        _trip = trip;
        var changes = pending.ToList();

        if (changes.Count > MaxChanges)
        {
            throw new DomainException($"A plan cannot have more than {MaxChanges} changes.");
        }

        Commit(changes);
        _nextNumber = changes
            .Select(change => NewNumber(change.Ref))
            .DefaultIfEmpty(0)
            .Max() + 1;
    }

    public IReadOnlyList<PlanChangeDto> Changes => _changes;

    public PlannerSnapshot Snapshot()
    {
        var activities = _activitiesByRef
            .Select(pair => new PlannedActivity(
                pair.Key,
                pair.Value.Name,
                pair.Value.Date,
                pair.Value.TimeSlot.Start,
                pair.Value.TimeSlot.End,
                IsNew(pair.Key) || _changes.Any(change => change.Ref == pair.Key)))
            .OrderBy(activity => activity.Date)
            .ThenBy(activity => activity.StartTime)
            .ToList();
        var stays = _trip.Stays
            .OrderBy(stay => stay.CheckIn)
            .Select(stay => new PlannedStay(stay.Name, stay.CheckIn, stay.CheckOut))
            .ToList();

        return new PlannerSnapshot(
            _trip.Name,
            _trip.Destination?.Name,
            _trip.Period.Start,
            _trip.Period.End,
            activities,
            stays);
    }

    public IReadOnlyList<PlannedStop> StopsOn(DateOnly date) =>
        _activitiesByRef
            .Where(pair => pair.Value.Date == date)
            .OrderBy(pair => pair.Value.TimeSlot.Start)
            .Select(pair => new PlannedStop(pair.Key, pair.Value))
            .ToList();

    public Stay? StayBefore(DateOnly date) => _trip.StayForNight(date.AddDays(-1));

    public IReadOnlyList<DateOnly> ChangedDays() =>
        _changes
            .SelectMany(change => change.FromDate is { } from ? [change.Date, from] : new[] { change.Date })
            .Distinct()
            .Order()
            .ToList();

    public PlannedActivity Add(
        string name,
        Place? place,
        DateOnly date,
        TimeSlot timeSlot,
        ActivityCategory category,
        Money cost)
    {
        var change = new PlanChangeDto
        {
            Kind = PlanChangeKind.Add,
            Ref = $"{NewRefPrefix}{_nextNumber}",
            Name = name,
            Place = place?.ToDto(),
            Date = date,
            StartTime = timeSlot.Start,
            EndTime = timeSlot.End,
            Category = category,
            Cost = cost.Amount,
            Currency = cost.Currency,
        };

        Commit([.. _changes, change]);
        _nextNumber++;
        return Planned(change.Ref);
    }

    public PlannedActivity Move(string reference, DateOnly date, TimeOnly startTime)
    {
        var activity = Find(reference);
        var timeSlot = activity.TimeSlot.StartingAt(startTime);
        var changes = _changes.ToList();

        if (IsNew(reference))
        {
            var index = changes.FindIndex(change => change.Ref == reference);
            changes[index] = Copy(changes[index], date, timeSlot);
        }
        else
        {
            var original = Original(reference);
            changes.RemoveAll(change => change.Ref == reference);
            changes.Add(new PlanChangeDto
            {
                Kind = PlanChangeKind.Move,
                Ref = reference,
                Name = original.Name,
                Date = date,
                StartTime = timeSlot.Start,
                EndTime = timeSlot.End,
                FromDate = original.Date,
                FromStartTime = original.TimeSlot.Start,
            });
        }

        Commit(changes);
        return Planned(reference);
    }

    public string Remove(string reference)
    {
        var name = Find(reference).Name;
        var changes = _changes.Where(change => change.Ref != reference).ToList();

        if (!IsNew(reference))
        {
            var original = Original(reference);
            changes.Add(new PlanChangeDto
            {
                Kind = PlanChangeKind.Remove,
                Ref = reference,
                Name = original.Name,
                Date = original.Date,
                StartTime = original.TimeSlot.Start,
                EndTime = original.TimeSlot.End,
            });
        }

        Commit(changes);
        return name;
    }

    private void Commit(List<PlanChangeDto> changes)
    {
        if (changes.Count > MaxChanges)
        {
            throw new DomainException($"A plan cannot have more than {MaxChanges} changes.");
        }

        var (activitiesByRef, replayed) = Replay(changes);
        _activitiesByRef = activitiesByRef;
        _changes = replayed;
    }

    private (Dictionary<string, Activity>, List<PlanChangeDto>) Replay(List<PlanChangeDto> changes)
    {
        var sandbox = Trip.Create(_trip.Name, _trip.Period.Start, _trip.Period.End);
        var activitiesByRef = new Dictionary<string, Activity>();

        foreach (var original in _trip.Activities)
        {
            var copy = sandbox.AddActivity(
                original.Name,
                original.Date,
                original.TimeSlot,
                original.Cost,
                original.Place,
                original.Details);

            if (original.ArrivalMode is not null)
            {
                sandbox.SetArrivalMode(copy.Id, original.ArrivalMode);
            }

            activitiesByRef[original.Id.ToString()] = copy;
        }

        var replayed = new List<PlanChangeDto>();

        foreach (var change in changes)
        {
            replayed.Add(Apply(sandbox, activitiesByRef, change));
        }

        return (activitiesByRef, replayed);
    }

    private static PlanChangeDto Apply(Trip sandbox, Dictionary<string, Activity> activitiesByRef, PlanChangeDto change)
    {
        switch (change.Kind)
        {
            case PlanChangeKind.Add:
                if (!IsNew(change.Ref) || activitiesByRef.ContainsKey(change.Ref))
                {
                    throw new DomainException($"\"{change.Ref}\" is not a valid reference for a new activity.");
                }

                var added = sandbox.AddActivity(
                    change.Name,
                    change.Date,
                    new TimeSlot(change.StartTime, change.EndTime),
                    new Money(change.Cost, change.Currency),
                    change.Place?.ToPlace(),
                    new ActivityDetails(change.Category));
                activitiesByRef[change.Ref] = added;
                return Copy(change, added.Date, added.TimeSlot, added.Name);

            case PlanChangeKind.Move:
                var moved = sandbox.MoveActivity(FindIn(activitiesByRef, change.Ref).Id, change.Date, change.StartTime);
                return Copy(change, moved.Date, moved.TimeSlot);

            case PlanChangeKind.Remove:
                sandbox.RemoveActivity(FindIn(activitiesByRef, change.Ref).Id);
                activitiesByRef.Remove(change.Ref);
                return change;

            default:
                throw new DomainException("Unknown plan change.");
        }
    }

    private Activity Find(string reference) => FindIn(_activitiesByRef, reference);

    private static Activity FindIn(Dictionary<string, Activity> activitiesByRef, string reference) =>
        activitiesByRef.TryGetValue(reference.Trim(), out var activity)
            ? activity
            : throw new DomainException($"There is no activity \"{reference}\" in the plan.");

    private Activity Original(string reference) =>
        _trip.Activities.First(activity => activity.Id.ToString() == reference);

    private PlannedActivity Planned(string reference)
    {
        var activity = _activitiesByRef[reference];
        return new PlannedActivity(reference, activity.Name, activity.Date, activity.TimeSlot.Start, activity.TimeSlot.End, true);
    }

    private static PlanChangeDto Copy(PlanChangeDto change, DateOnly date, TimeSlot timeSlot, string? name = null) => new()
    {
        Kind = change.Kind,
        Ref = change.Ref,
        Name = name ?? change.Name,
        Place = change.Place,
        Date = date,
        StartTime = timeSlot.Start,
        EndTime = timeSlot.End,
        FromDate = change.FromDate,
        FromStartTime = change.FromStartTime,
        Category = change.Category,
        Cost = change.Cost,
        Currency = change.Currency,
    };

    private static bool IsNew(string reference) => reference.StartsWith(NewRefPrefix, StringComparison.Ordinal);

    private static int NewNumber(string reference) =>
        IsNew(reference) && int.TryParse(reference[NewRefPrefix.Length..], out var number) ? number : 0;
}
