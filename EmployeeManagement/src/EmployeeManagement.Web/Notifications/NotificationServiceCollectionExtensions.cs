namespace EmployeeManagement.Web.Notifications;

public static class NotificationServiceCollectionExtensions
{
    public static IServiceCollection AddNotifications(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<NotificationOptions>(configuration.GetSection("Notifications"));
        services.Configure<EmailOptions>(configuration.GetSection("Notifications:Email"));

        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<INotificationQueryService, NotificationQueryService>();

        // The ONLY place that lists channels. Add one line here to add a channel.
        services.AddNotificationChannel<EmailNotificationChannel>();
        services.AddNotificationChannel<InAppNotificationChannel>();

        return services;
    }

    public static IServiceCollection AddNotificationChannel<TChannel>(this IServiceCollection services)
        where TChannel : class, INotificationChannel =>
        services.AddScoped<INotificationChannel, TChannel>();
}
