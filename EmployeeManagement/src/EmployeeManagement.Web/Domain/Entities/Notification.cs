namespace EmployeeManagement.Web.Domain.Entities;

/// <summary>
/// One delivery record per (event, channel). Doubles as the in-app inbox
/// (Channel = "InApp") and as the delivery/audit log for every other channel.
/// EmployeeId is intentionally NOT a foreign key: notifications must survive employee deletion.
/// </summary>
public class Notification
{
    public int Id { get; set; }
    public NotificationEventType EventType { get; set; }
    public string Channel { get; set; } = string.Empty;
    public string Recipient { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    public NotificationStatus Status { get; set; }
    public int Attempts { get; set; }
    public string? ErrorMessage { get; set; }

    public int? EmployeeId { get; set; }
    public string? EmployeeName { get; set; }

    public bool IsRead { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? SentAtUtc { get; set; }
}
