namespace TripWise.Infrastructure.Travel;

public class GoogleRoutesOptions
{
    public const string SectionName = "GoogleRoutes";

    public Uri BaseUrl { get; set; } = new("https://routes.googleapis.com/");
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(8);
    public TimeSpan CacheDuration { get; set; } = TimeSpan.FromHours(24);
}
