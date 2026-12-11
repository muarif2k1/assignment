using EmployeeManagement.Web.Notifications;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Web.ViewComponents;

public class NotificationBellViewComponent : ViewComponent
{
    private readonly INotificationQueryService _queries;
    private readonly ILogger<NotificationBellViewComponent> _logger;

    public NotificationBellViewComponent(INotificationQueryService queries, ILogger<NotificationBellViewComponent> logger)
    {
        _queries = queries;
        _logger = logger;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        try
        {
            return View(await _queries.GetUnreadInAppCountAsync(HttpContext.RequestAborted));
        }
        catch (Exception ex)
        {
            // The bell is decoration; it must never break page rendering.
            _logger.LogWarning(ex, "Could not load unread notification count");
            return View(0);
        }
    }
}
