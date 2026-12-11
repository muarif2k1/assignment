using EmployeeManagement.Web.Domain;

namespace EmployeeManagement.Web.Notifications;

/// <summary>Builds subject/body text for each event. Kept separate so channels stay transport-only.</summary>
public static class NotificationTemplates
{
    public static (string Subject, string Body) For(EmployeeEvent e)
    {
        var when = e.OccurredAtUtc.ToString("yyyy-MM-dd HH:mm 'UTC'");
        return e.Type switch
        {
            NotificationEventType.EmployeeCreated => (
                $"Employee created: {e.EmployeeName}",
                $"Employee {e.EmployeeName} ({e.EmployeeEmail}) was created on {when}."),
            NotificationEventType.EmployeeUpdated => (
                $"Employee updated: {e.EmployeeName}",
                $"The record of employee {e.EmployeeName} ({e.EmployeeEmail}) was updated on {when}."),
            NotificationEventType.EmployeeDeleted => (
                $"Employee deleted: {e.EmployeeName}",
                $"Employee {e.EmployeeName} ({e.EmployeeEmail}) was deleted on {when}."),
            _ => throw new ArgumentOutOfRangeException(nameof(e), e.Type, "Unknown notification event type.")
        };
    }
}
