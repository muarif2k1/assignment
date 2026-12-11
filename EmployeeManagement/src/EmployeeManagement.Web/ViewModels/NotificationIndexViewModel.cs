using EmployeeManagement.Web.Notifications;
using EmployeeManagement.Web.Services.Common;

namespace EmployeeManagement.Web.ViewModels;

public sealed class NotificationIndexViewModel
{
    public NotificationListQuery Query { get; init; } = new();
    public PagedResult<NotificationListItem> Result { get; init; } = new();
    public IReadOnlyList<string> Channels { get; init; } = Array.Empty<string>();
}
