using EmployeeManagement.Web.Domain;

namespace EmployeeManagement.Web.Notifications;

/// <summary>The "subject" of the Observer pattern: a domain event raised after an employee change is committed.</summary>
public sealed record EmployeeEvent(
    NotificationEventType Type,
    int EmployeeId,
    string EmployeeName,
    string EmployeeEmail,
    DateTime OccurredAtUtc);

/// <summary>Channel-agnostic content that is handed to a channel for delivery.</summary>
public sealed record NotificationMessage(string Recipient, string Subject, string Body);
