using System.ComponentModel.DataAnnotations;
using TripWise.Domain;

namespace TripWise.Application.Dtos;

public class TravelLegDto
{
    public Guid? FromActivityId { get; set; }
    public Guid? ToActivityId { get; set; }
    public Guid? FromStayId { get; set; }
    public Guid? ToStayId { get; set; }
    public DateOnly Date { get; set; }
    public TravelMode Mode { get; set; }
    public bool ModeChosen { get; set; }
    public bool Found { get; set; }
    public int DistanceMeters { get; set; }
    public int DurationMinutes { get; set; }
    public int Transfers { get; set; }
    public int GapMinutes { get; set; }
    public bool NotEnoughTime { get; set; }
}

public class ArrivalModeDto
{
    [EnumDataType(typeof(TravelMode))]
    public TravelMode? Mode { get; set; }
}

public enum BestRouteOutcome
{
    Shorter,
    AlreadyBest,
    TooFewPlaces,
    DoesNotFit,
}

public class BestRouteDto
{
    public DateOnly Date { get; set; }
    public BestRouteOutcome Outcome { get; set; }
    public int CurrentTravelMinutes { get; set; }
    public int ProposedTravelMinutes { get; set; }
    public int SavedMinutes { get; set; }
    public List<RoutedActivityDto> Activities { get; set; } = [];
}

public class RoutedActivityDto
{
    public Guid ActivityId { get; set; }
    public string Name { get; set; } = string.Empty;
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool Fixed { get; set; }
    public bool Moved { get; set; }
}

public class DayTimesDto
{
    [Required]
    public List<ActivityStartDto> StartTimes { get; set; } = [];
}

public class ActivityStartDto
{
    public Guid ActivityId { get; set; }
    public TimeOnly StartTime { get; set; }
}
