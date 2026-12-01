namespace TripWise.Application.Dtos;

public class AlternativeDto
{
    public PlaceDto Place { get; set; } = new();
    public int DistanceMeters { get; set; }
    public double? Rating { get; set; }
    public int? RatingCount { get; set; }
    public bool? OpenAtActivityTime { get; set; }
}
