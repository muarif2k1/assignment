using EmployeeManagement.Web.Domain;

namespace EmployeeManagement.Web.Notifications;

public interface INotificationService
{
    /// <summary>
    /// Fans the event out to every registered channel. Implementations MUST NOT throw:
    /// a notification problem may never affect the business operation that raised the event.
    /// </summary>
    Task PublishAsync(EmployeeEvent employeeEvent, CancellationToken cancellationToken = default);

    /// <summary>Manually retries a Failed notification. Returns null if it is not found / not failed.</summary>
    Task<NotificationStatus?> RetryAsync(int notificationId, CancellationToken cancellationToken = default);
}
