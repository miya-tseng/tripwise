using Microsoft.EntityFrameworkCore;
using TripWise.Application.Access;
using TripWise.Domain;

namespace TripWise.Infrastructure.Data.Repositories;

public class TripAccess(AppDbContext dbContext) : ITripAccess
{
    public async Task<TripRole?> RoleAsync(Guid tripId, Guid userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Trips
            .Where(trip => trip.Id == tripId)
            .SelectMany(trip => trip.Members)
            .Where(member => member.UserId == userId)
            .Select(member => (TripRole?)member.Role)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
