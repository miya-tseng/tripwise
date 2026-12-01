namespace TripWise.Application.Dtos;

public class LinkedPlacesDto
{
    public List<LinkedPlaceDto> Linked { get; set; } = [];
    public List<string> NotFound { get; set; } = [];
}

public class LinkedPlaceDto
{
    public Guid ActivityId { get; set; }
    public string ActivityName { get; set; } = string.Empty;
    public PlaceDto Place { get; set; } = null!;
}
