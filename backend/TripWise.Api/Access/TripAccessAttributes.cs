namespace TripWise.Api.Access;

[AttributeUsage(AttributeTargets.Method)]
public sealed class TripOwnerOnlyAttribute : Attribute;

[AttributeUsage(AttributeTargets.Method)]
public sealed class ViewersAllowedAttribute : Attribute;
