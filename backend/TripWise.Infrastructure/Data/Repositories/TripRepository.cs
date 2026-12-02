using Microsoft.EntityFrameworkCore;
using TripWise.Application.Access;
using TripWise.Domain;

namespace TripWise.Infrastructure.Data.Repositories;

public class TripRepository(AppDbContext dbContext, ICurrentUser currentUser) : ITripRepository
{
    public async Task AddAsync(Trip trip, CancellationToken cancellationToken = default)
    {
        if (!trip.HasMembers && currentUser.Id is { } userId)
        {
            trip.MakeOwner(userId);
        }

        dbContext.Trips.Add(trip);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<Trip?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.Id;

        return Complete(dbContext.Trips)
            .FirstOrDefaultAsync(
                trip => trip.Id == id && trip.Members.Any(member => member.UserId == userId),
                cancellationToken);
    }

    public async Task<IReadOnlyList<Trip>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var userId = currentUser.Id;

        return await dbContext.Trips
            .Include(trip => trip.Members)
            .Where(trip => trip.Members.Any(member => member.UserId == userId))
            .OrderBy(trip => trip.Period.Start)
            .ToListAsync(cancellationToken);
    }

    public Task<Trip?> GetByInviteTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        return Complete(dbContext.Trips)
            .FirstOrDefaultAsync(trip => trip.InviteToken != null && trip.InviteToken == token, cancellationToken);
    }

    public async Task UpdateAsync(Trip trip, CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Trip trip, CancellationToken cancellationToken = default)
    {
        dbContext.Trips.Remove(trip);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<Trip> Complete(IQueryable<Trip> trips) =>
        trips
            .Include(trip => trip.Activities)
            .Include(trip => trip.Stays)
            .Include(trip => trip.Checklist)
            .Include(trip => trip.Members)
            .AsSplitQuery();
}
