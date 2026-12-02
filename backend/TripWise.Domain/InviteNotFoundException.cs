namespace TripWise.Domain;

public class InviteNotFoundException()
    : DomainException("This invite link is not valid anymore.", ErrorCodes.InviteNotFound);
