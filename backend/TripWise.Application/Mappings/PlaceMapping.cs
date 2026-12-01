using TripWise.Application.Dtos;
using TripWise.Domain;

namespace TripWise.Application.Mappings;

public static class PlaceMapping
{
    public static PlaceDto ToDto(this Place place) => new()
    {
        PlaceId = place.PlaceId,
        Name = place.Name,
        Address = place.Address,
        Latitude = place.Latitude,
        Longitude = place.Longitude,
        GoogleMapsUri = place.GoogleMapsUri,
    };

    public static Place ToPlace(this PlaceDto place) => new(
        place.PlaceId,
        place.Name,
        place.Address,
        place.Latitude,
        place.Longitude,
        place.GoogleMapsUri);
}
