using TripWise.Domain;

namespace TripWise.Application.Dtos;

public class TripDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int Days { get; set; }
    public PlaceDto? Destination { get; set; }
    public TripRole? Role { get; set; }
}
