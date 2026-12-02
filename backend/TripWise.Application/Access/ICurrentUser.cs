using TripWise.Domain;

namespace TripWise.Application.Access;

public interface ICurrentUser
{
    Guid? Id { get; }

    Guid RequiredId => Id ?? throw new DomainException("Sign in to continue.", ErrorCodes.NotSignedIn);
}
