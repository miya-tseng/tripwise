namespace TripWise.Domain;

public class DomainException(
    string message,
    string code = ErrorCodes.BusinessRuleViolation,
    IReadOnlyDictionary<string, object>? arguments = null) : Exception(message)
{
    public string Code { get; } = code;

    public IReadOnlyDictionary<string, object> Arguments { get; } = arguments ?? new Dictionary<string, object>();
}
