using Microsoft.EntityFrameworkCore;
using TripWise.Application.Access;

namespace TripWise.Infrastructure.Data.Identity;

public class UserDirectory(AppDbContext dbContext) : IUserDirectory
{
    public async Task<IReadOnlyDictionary<Guid, UserSummary>> FindAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken = default)
    {
        var ids = userIds.Distinct().ToList();

        return await dbContext.Users
            .Where(user => ids.Contains(user.Id))
            .Select(user => new UserSummary(user.Id, user.DisplayName, user.Email ?? string.Empty))
            .ToDictionaryAsync(user => user.Id, cancellationToken);
    }
}
