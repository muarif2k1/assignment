namespace EmployeeManagement.Web.Notifications;

/// <summary>
/// In-app channel. The persisted Notification row (written by the dispatcher) IS the in-app message:
/// the navbar bell and the Notifications page read it. Swap SendAsync for a SignalR push to make it real-time.
/// </summary>
public sealed class InAppNotificationChannel : INotificationChannel
{
    public string Name => NotificationChannelNames.InApp;

    public string ResolveRecipient(EmployeeEvent employeeEvent) => "Administrators";

    public Task SendAsync(NotificationMessage message, CancellationToken cancellationToken) => Task.CompletedTask;
}
