using TripWise.Domain;

namespace TripWise.Application.Access;

public interface ITripAccess
{
    Task<TripRole?> RoleAsync(Guid tripId, Guid userId, CancellationToken cancellationToken = default);
}
