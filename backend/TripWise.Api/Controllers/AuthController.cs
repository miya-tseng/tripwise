using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TripWise.Api.Access;
using TripWise.Domain;
using TripWise.Infrastructure.Data.Identity;

namespace TripWise.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    UserManager<AppUser> users,
    SignInManager<AppUser> signIn,
    GoogleAuthOptions google) : ControllerBase
{
    private const string GoogleFailed = "/login?error=google";

    [HttpGet("me")]
    public async Task<ActionResult<MeDto>> Me()
    {
        var user = await users.GetUserAsync(User);
        return user is null ? Unauthorized() : ToMe(user);
    }

    [AllowAnonymous]
    [HttpGet("providers")]
    public AuthProvidersDto Providers() => new() { Google = google.Enabled };

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<MeDto>> Register(RegisterDto input)
    {
        var email = input.Email.Trim();
        var user = new AppUser { UserName = email, Email = email, DisplayName = input.Name.Trim() };
        var result = await users.CreateAsync(user, input.Password);

        if (!result.Succeeded)
        {
            throw RegistrationError(result);
        }

        await signIn.SignInAsync(user, isPersistent: true);
        return ToMe(user);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<MeDto>> Login(LoginDto input)
    {
        var user = await users.FindByEmailAsync(input.Email.Trim());
        var result = user is null
            ? Microsoft.AspNetCore.Identity.SignInResult.Failed
            : await signIn.PasswordSignInAsync(user, input.Password, isPersistent: true, lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            throw new DomainException("The email or password is not correct.", ErrorCodes.InvalidCredentials);
        }

        return ToMe(user!);
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return NoContent();
    }

    [AllowAnonymous]
    [HttpGet("google")]
    public IActionResult Google([FromQuery] string? returnUrl)
    {
        if (!google.Enabled)
        {
            return NotFound();
        }

        var done = Url.Action(nameof(GoogleDone), new { returnUrl = LocalPath(returnUrl) });
        var properties = signIn.ConfigureExternalAuthenticationProperties(GoogleAuthOptions.Scheme, done);
        return Challenge(properties, GoogleAuthOptions.Scheme);
    }

    [AllowAnonymous]
    [HttpGet("google/done")]
    public async Task<IActionResult> GoogleDone([FromQuery] string? returnUrl)
    {
        var target = LocalPath(returnUrl);
        var info = await signIn.GetExternalLoginInfoAsync();

        if (info is null)
        {
            return LocalRedirect(GoogleFailed);
        }

        var existing = await signIn.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: true);

        if (existing.Succeeded)
        {
            return LocalRedirect(target);
        }

        var email = info.Principal.FindFirstValue(ClaimTypes.Email);

        if (string.IsNullOrWhiteSpace(email))
        {
            return LocalRedirect(GoogleFailed);
        }

        var user = await users.FindByEmailAsync(email);

        if (user is null)
        {
            user = new AppUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DisplayName = info.Principal.FindFirstValue(ClaimTypes.Name) ?? email,
            };

            if (!(await users.CreateAsync(user)).Succeeded)
            {
                return LocalRedirect(GoogleFailed);
            }
        }

        if (!(await users.AddLoginAsync(user, info)).Succeeded)
        {
            return LocalRedirect(GoogleFailed);
        }

        await signIn.SignInAsync(user, isPersistent: true);
        return LocalRedirect(target);
    }

    private static string LocalPath(string? returnUrl) =>
        returnUrl is { Length: > 0 } && returnUrl.StartsWith('/') && !returnUrl.StartsWith("//") && !returnUrl.StartsWith("/\\")
            ? returnUrl
            : "/";

    private static MeDto ToMe(AppUser user) => new()
    {
        Id = user.Id,
        Email = user.Email ?? string.Empty,
        Name = user.DisplayName,
    };

    private static DomainException RegistrationError(IdentityResult result)
    {
        if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
        {
            return new DomainException("An account with this email already exists.", ErrorCodes.EmailTaken);
        }

        if (result.Errors.Any(error => error.Code.StartsWith("Password", StringComparison.Ordinal)))
        {
            return new DomainException(
                $"The password needs at least {AuthSetup.MinPasswordLength} characters.",
                ErrorCodes.WeakPassword,
                new Dictionary<string, object> { ["minLength"] = AuthSetup.MinPasswordLength });
        }

        return new DomainException(string.Join(" ", result.Errors.Select(error => error.Description)), ErrorCodes.ValidationFailed);
    }
}
