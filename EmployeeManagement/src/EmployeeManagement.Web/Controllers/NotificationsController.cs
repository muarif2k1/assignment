using EmployeeManagement.Web.Domain;
using EmployeeManagement.Web.Notifications;
using EmployeeManagement.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Web.Controllers;

public class NotificationsController : Controller
{
    private readonly INotificationQueryService _queries;
    private readonly INotificationService _notifications;

    public NotificationsController(INotificationQueryService queries, INotificationService notifications)
    {
        _queries = queries;
        _notifications = notifications;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] NotificationListQuery query, CancellationToken ct)
    {
        var result = await _queries.GetPagedAsync(query, ct);
        query.Page = result.Page;

        return View(new NotificationIndexViewModel
        {
            Query = query,
            Result = result,
            Channels = await _queries.GetChannelNamesAsync(ct)
        });
    }

    [HttpPost]
    public async Task<IActionResult> MarkRead(int id, CancellationToken ct)
    {
        await _queries.MarkReadAsync(id, ct);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        await _queries.MarkAllInAppReadAsync(ct);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Retry(int id)
    {
        var status = await _notifications.RetryAsync(id);
        switch (status)
        {
            case NotificationStatus.Sent:
                TempData["Success"] = "The notification was delivered.";
                break;
            case NotificationStatus.Failed:
                TempData["Error"] = "Delivery failed again. See the error column for details.";
                break;
            default:
                TempData["Warning"] = "That notification can no longer be retried.";
                break;
        }

        return RedirectToAction(nameof(Index));
    }
}
