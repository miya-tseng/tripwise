namespace TripWise.Domain;

public class TripMember
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public TripRole Role { get; private set; }

    private TripMember() { }

    internal static TripMember Create(Guid userId, TripRole role) => new()
    {
        Id = Guid.CreateVersion7(),
        UserId = userId,
        Role = role,
    };

    internal void ChangeRole(TripRole role)
    {
        Role = role;
    }
}
