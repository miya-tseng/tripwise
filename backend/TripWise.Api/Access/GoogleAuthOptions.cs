namespace TripWise.Api.Access;

public class GoogleAuthOptions
{
    public const string SectionName = "Authentication:Google";
    public const string Scheme = "Google";

    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }

    public bool Enabled => !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);
}
