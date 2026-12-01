using TripWise.Domain;

namespace TripWise.Application;

public class ExternalServiceUnavailableException(
    string message,
    Exception? innerException = null,
    string code = ErrorCodes.ExternalServiceUnavailable) : Exception(message, innerException)
{
    public string Code { get; } = code;
}
