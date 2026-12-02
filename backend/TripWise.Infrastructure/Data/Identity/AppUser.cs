using Microsoft.AspNetCore.Identity;

namespace TripWise.Infrastructure.Data.Identity;

public class AppUser : IdentityUser<Guid>
{
    public const int MaxDisplayNameLength = 100;

    public string DisplayName { get; set; } = string.Empty;
}
