using TripWise.Domain;

namespace TripWise.Application.Dtos;

public enum PlanChangeKind
{
    Add,
    Move,
    Remove,
}

public class PlanChangeDto
{
    public PlanChangeKind Kind { get; set; }
    public string Ref { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public PlaceDto? Place { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public DateOnly? FromDate { get; set; }
    public TimeOnly? FromStartTime { get; set; }
    public ActivityCategory Category { get; set; }
    public decimal Cost { get; set; }
    public string Currency { get; set; } = Money.HomeCurrency;
}
