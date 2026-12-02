namespace TripWise.Api.Mail;

public static class MailSetup
{
    public static IServiceCollection AddTripWiseMail(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(MailOptions.SectionName).Get<MailOptions>() ?? new MailOptions();
        services.AddSingleton(options);

        if (options.UsesSmtp)
        {
            services.AddSingleton<IMailSender, SmtpMailSender>();
        }
        else
        {
            services.AddSingleton<IMailSender, LogMailSender>();
        }

        return services;
    }
}
