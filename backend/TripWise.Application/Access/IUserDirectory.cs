namespace TripWise.Application.Access;

public sealed record UserSummary(Guid Id, string Name, string Email);

public interface IUserDirectory
{
    Task<IReadOnlyDictionary<Guid, UserSummary>> FindAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken = default);
}
