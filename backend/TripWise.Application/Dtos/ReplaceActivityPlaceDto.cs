using System.ComponentModel.DataAnnotations;
using TripWise.Domain;

namespace TripWise.Application.Dtos;

public class ReplaceActivityPlaceDto
{
    [Required]
    [StringLength(Place.MaxPlaceIdLength)]
    public string? PlaceId { get; set; }
}
