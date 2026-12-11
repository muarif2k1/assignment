namespace EmployeeManagement.Web.Notifications;

/// <summary>
/// Strategy / observer contract for one delivery channel (Email, In-App, SMS, Slack ...).
/// To add a channel: implement this interface and register it with AddNotificationChannel&lt;T&gt;().
/// Nothing else in the application has to change.
/// </summary>
public interface INotificationChannel
{
    /// <summary>Unique, stable channel name; stored with every notification record.</summary>
    string Name { get; }

    /// <summary>Who receives the message on this channel (an email address, a user group, a phone number ...).</summary>
    string ResolveRecipient(EmployeeEvent employeeEvent);

    /// <summary>Delivers the message. Throw on failure - the dispatcher records the failure and retries.</summary>
    Task SendAsync(NotificationMessage message, CancellationToken cancellationToken);
}

public static class NotificationChannelNames
{
    public const string Email = "Email";
    public const string InApp = "InApp";
}
