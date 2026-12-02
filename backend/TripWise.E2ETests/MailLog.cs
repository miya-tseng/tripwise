using System.Text.RegularExpressions;

namespace TripWise.E2ETests;

public static partial class MailLog
{
    public static string? Path => Environment.GetEnvironmentVariable("E2E_MAIL_LOG");

    public static async Task<string> ResetLinkForAsync(string email)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);

        while (DateTime.UtcNow < deadline)
        {
            var link = FindResetLink(await ReadAsync(), email);

            if (link is not null)
            {
                return link;
            }

            await Task.Delay(200);
        }

        throw new AssertionException($"No reset email for {email} in {Path}");
    }

    private static async Task<string> ReadAsync()
    {
        await using var stream = new FileStream(Path!, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync();
    }

    private static string? FindResetLink(string log, string email)
    {
        var start = log.LastIndexOf($"Mail to {email}:", StringComparison.Ordinal);

        if (start < 0)
        {
            return null;
        }

        var match = ResetLink().Match(log, start);
        return match.Success ? match.Value : null;
    }

    [GeneratedRegex(@"https?://\S+/reset-password\?\S+")]
    private static partial Regex ResetLink();
}
