using System.ComponentModel.DataAnnotations;
using TripWise.Domain;

namespace TripWise.Application.Dtos;

public class TravelLegDto
{
    public Guid FromActivityId { get; set; }
    public Guid ToActivityId { get; set; }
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
