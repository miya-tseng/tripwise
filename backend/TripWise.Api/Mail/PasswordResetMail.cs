namespace TripWise.Api.Mail;

public static class PasswordResetMail
{
    public static MailMessage Create(string to, string name, string link, string? locale) =>
        locale is not null && locale.StartsWith("zh", StringComparison.OrdinalIgnoreCase)
            ? new MailMessage(
                to,
                "重設你的 TripWise 密碼",
                $"""
                {name} 你好：

                請點下面的連結設定新密碼，連結會在 1 天後失效：
                {link}

                如果你沒有要求重設密碼，可以忽略這封信，你的密碼不會改變。
                """)
            : new MailMessage(
                to,
                "Reset your TripWise password",
                $"""
                Hi {name},

                Open this link to choose a new password. It works for 1 day:
                {link}

                If you did not ask to reset your password, you can ignore this email and your password stays the same.
                """);
}
