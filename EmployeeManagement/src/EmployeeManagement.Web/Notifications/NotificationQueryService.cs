using EmployeeManagement.Web.Data;
using EmployeeManagement.Web.Domain;
using EmployeeManagement.Web.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Web.Notifications;

public sealed class NotificationListQuery
{
    public string? Channel { get; set; }
    public NotificationStatus? Status { get; set; }
    public int Page { get; set; } = 1;
    public const int PageSize = 20;
}

public sealed class NotificationListItem
{
    public int Id { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public NotificationEventType EventType { get; init; }
    public string Channel { get; init; } = string.Empty;
    public string Recipient { get; init; } = string.Empty;
    public string Subject { get; init; } = string.Empty;
    public NotificationStatus Status { get; init; }
    public int Attempts { get; init; }
    public string? ErrorMessage { get; init; }
    public bool IsRead { get; init; }
}

public interface INotificationQueryService
{
    Task<PagedResult<NotificationListItem>> GetPagedAsync(NotificationListQuery query, CancellationToken ct = default);
    Task<int> GetUnreadInAppCountAsync(CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetChannelNamesAsync(CancellationToken ct = default);
    Task MarkReadAsync(int id, CancellationToken ct = default);
    Task MarkAllInAppReadAsync(CancellationToken ct = default);
}

public sealed class NotificationQueryService : INotificationQueryService
{
    private readonly AppDbContext _db;

    public NotificationQueryService(AppDbContext db) => _db = db;

    public async Task<PagedResult<NotificationListItem>> GetPagedAsync(NotificationListQuery query, CancellationToken ct = default)
    {
        IQueryable<Domain.Entities.Notification> q = _db.Notifications.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Channel))
        {
            var channel = query.Channel;
            q = q.Where(n => n.Channel == channel);
        }

        if (query.Status.HasValue)
        {
            var status = query.Status.Value;
            q = q.Where(n => n.Status == status);
        }

        var total = await q.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)NotificationListQuery.PageSize));
        var page = Math.Clamp(query.Page, 1, totalPages);

        var items = await q
            .OrderByDescending(n => n.CreatedAtUtc).ThenByDescending(n => n.Id)
            .Skip((page - 1) * NotificationListQuery.PageSize)
            .Take(NotificationListQuery.PageSize)
            .Select(n => new NotificationListItem
            {
                Id = n.Id,
                CreatedAtUtc = n.CreatedAtUtc,
                EventType = n.EventType,
                Channel = n.Channel,
                Recipient = n.Recipient,
                Subject = n.Subject,
                Status = n.Status,
                Attempts = n.Attempts,
                ErrorMessage = n.ErrorMessage,
                IsRead = n.IsRead
            })
            .ToListAsync(ct);

        return new PagedResult<NotificationListItem>
        {
            Items = items,
            Page = page,
            PageSize = NotificationListQuery.PageSize,
            TotalCount = total
        };
    }

    public Task<int> GetUnreadInAppCountAsync(CancellationToken ct = default) =>
        _db.Notifications.CountAsync(n =>
            n.Channel == NotificationChannelNames.InApp && !n.IsRead && n.Status == NotificationStatus.Sent, ct);

    public async Task<IReadOnlyList<string>> GetChannelNamesAsync(CancellationToken ct = default) =>
        await _db.Notifications.AsNoTracking().Select(n => n.Channel).Distinct().OrderBy(c => c).ToListAsync(ct);

    public async Task MarkReadAsync(int id, CancellationToken ct = default)
    {
        var notification = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id, ct);
        if (notification is null || notification.IsRead)
            return;

        notification.IsRead = true;
        await _db.SaveChangesAsync(ct);
    }

    public Task MarkAllInAppReadAsync(CancellationToken ct = default) =>
        _db.Notifications
            .Where(n => n.Channel == NotificationChannelNames.InApp && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true), ct);
}
