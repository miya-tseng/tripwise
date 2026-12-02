namespace TripWise.Domain;

public class TripAccessDeniedException(string code, string message) : DomainException(message, code);
