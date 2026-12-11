namespace EmployeeManagement.Web.Domain;

public enum NotificationEventType
{
    EmployeeCreated,
    EmployeeUpdated,
    EmployeeDeleted
}

public enum NotificationStatus
{
    Pending,
    Sent,
    Failed
}
