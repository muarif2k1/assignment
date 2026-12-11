using EmployeeManagement.Web.Data;
using EmployeeManagement.Web.Domain;
using EmployeeManagement.Web.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EmployeeManagement.Web.Notifications;

/// <summary>
/// Observer-style dispatcher. Channels are discovered through DI (IEnumerable&lt;INotificationChannel&gt;),
/// so adding a channel never touches this class (Open/Closed principle).
/// For every (event, channel) a Notification row is written first (Pending), delivery is attempted
/// with retries, and the row is updated to Sent or Failed. A failing channel never blocks the others
/// and nothing here ever throws into the caller.
/// A fresh DbContext (IDbContextFactory) is used so notification persistence is isolated from the
/// request's own unit of work.
/// </summary>
public sealed class NotificationService : INotificationService
{
    private readonly IReadOnlyDictionary<string, INotificationChannel> _channels;
    private readonly IDbContextFactory<AppDbContext> _dbFactory;
    private readonly NotificationOptions _options;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        IEnumerable<INotificationChannel> channels,
        IDbContextFactory<AppDbContext> dbFactory,
        IOptions<NotificationOptions> options,
        ILogger<NotificationService> logger)
    {
        _channels = channels.ToDictionary(c => c.Name, StringComparer.OrdinalIgnoreCase);
        _dbFactory = dbFactory;
        _options = options.Value;
        _logger = logger;
    }

    public async Task PublishAsync(EmployeeEvent employeeEvent, CancellationToken cancellationToken = default)
    {
        (string subject, string body) content;
        try
        {
            content = NotificationTemplates.For(employeeEvent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not build notification for {EventType}", employeeEvent.Type);
            return;
        }

        foreach (var channel in _channels.Values)
        {
            try
            {
                await DeliverAsync(channel, employeeEvent, content.subject, content.body, cancellationToken);
            }
            catch (Exception ex)
            {
                // e.g. the notification table itself is unavailable. Log and carry on with the next channel.
                _logger.LogError(ex, "Notification for event {EventType} on channel {Channel} could not be processed",
                    employeeEvent.Type, channel.Name);
            }
        }
    }

    public async Task<NotificationStatus?> RetryAsync(int notificationId, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var notification = await db.Notifications.FirstOrDefaultAsync(n => n.Id == notificationId, cancellationToken);
        if (notification is null || notification.Status != NotificationStatus.Failed)
            return null;

        if (!_channels.TryGetValue(notification.Channel, out var channel))
        {
            notification.ErrorMessage = $"Channel '{notification.Channel}' is not registered.";
            await db.SaveChangesAsync(cancellationToken);
            return NotificationStatus.Failed;
        }

        await AttemptDeliveryAsync(db, channel, notification, maxAttempts: 1, cancellationToken);
        return notification.Status;
    }

    private async Task DeliverAsync(INotificationChannel channel, EmployeeEvent e, string subject, string body, CancellationToken ct)
    {
        var notification = new Notification
        {
            EventType = e.Type,
            Channel = channel.Name,
            Recipient = channel.ResolveRecipient(e),
            Subject = Truncate(subject, 200),
            Message = Truncate(body, 2000),
            Status = NotificationStatus.Pending,
            EmployeeId = e.EmployeeId,
            EmployeeName = Truncate(e.EmployeeName, 100),
            CreatedAtUtc = DateTime.UtcNow
        };

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        db.Notifications.Add(notification);
        await db.SaveChangesAsync(ct);

        await AttemptDeliveryAsync(db, channel, notification, _options.MaxAttempts, ct);
    }

    private async Task AttemptDeliveryAsync(AppDbContext db, INotificationChannel channel, Notification notification,
        int maxAttempts, CancellationToken ct)
    {
        var message = new NotificationMessage(notification.Recipient, notification.Subject, notification.Message);
        Exception? lastError = null;

        for (var attempt = 1; attempt <= Math.Max(1, maxAttempts); attempt++)
        {
            notification.Attempts++;
            try
            {
                await channel.SendAsync(message, ct);
                lastError = null;
                break;
            }
            catch (Exception ex)
            {
                lastError = ex;
                _logger.LogWarning(ex, "Attempt {Attempt}/{Max} to send notification {Id} via {Channel} failed",
                    attempt, maxAttempts, notification.Id, channel.Name);

                if (attempt < maxAttempts && _options.RetryDelayMilliseconds > 0)
                    await Task.Delay(_options.RetryDelayMilliseconds, CancellationToken.None);
            }
        }

        if (lastError is null)
        {
            notification.Status = NotificationStatus.Sent;
            notification.SentAtUtc = DateTime.UtcNow;
            notification.ErrorMessage = null;
        }
        else
        {
            notification.Status = NotificationStatus.Failed;
            notification.ErrorMessage = Truncate(lastError.Message, 1000);
        }

        await db.SaveChangesAsync(CancellationToken.None);
    }

    private static string Truncate(string value, int max) =>
        value.Length <= max ? value : value[..max];
}
