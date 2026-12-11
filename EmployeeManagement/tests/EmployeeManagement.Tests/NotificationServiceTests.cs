using EmployeeManagement.Web.Domain;
using EmployeeManagement.Web.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EmployeeManagement.Tests;

public class NotificationServiceTests
{
    private static readonly EmployeeEvent Created =
        new(NotificationEventType.EmployeeCreated, 1, "Asha Rao", "asha@example.com", DateTime.UtcNow);

    private static NotificationService Create(TestDb db, params INotificationChannel[] channels) =>
        new(channels, db,
            Options.Create(new NotificationOptions { MaxAttempts = 3, RetryDelayMilliseconds = 0 }),
            NullLogger<NotificationService>.Instance);

    [Fact]
    public async Task Publishes_to_every_registered_channel()
    {
        var db = new TestDb();
        var email = new FakeChannel("Email");
        var inApp = new FakeChannel("InApp");

        await Create(db, email, inApp).PublishAsync(Created);

        await using var ctx = db.CreateDbContext();
        var rows = await ctx.Notifications.ToListAsync();
        Assert.Equal(2, rows.Count);
        Assert.All(rows, r => Assert.Equal(NotificationStatus.Sent, r.Status));
    }

    [Fact]
    public async Task Failing_channel_is_recorded_and_does_not_block_other_channels_or_throw()
    {
        var db = new TestDb();
        var broken = new FakeChannel("Email") { AlwaysFail = true };
        var healthy = new FakeChannel("InApp");

        await Create(db, broken, healthy).PublishAsync(Created);   // must not throw

        await using var ctx = db.CreateDbContext();
        var email = await ctx.Notifications.SingleAsync(n => n.Channel == "Email");
        var inApp = await ctx.Notifications.SingleAsync(n => n.Channel == "InApp");

        Assert.Equal(NotificationStatus.Failed, email.Status);
        Assert.Equal(3, email.Attempts);
        Assert.Contains("unavailable", email.ErrorMessage);
        Assert.Equal(NotificationStatus.Sent, inApp.Status);
    }

    [Fact]
    public async Task Transient_failure_is_retried_and_succeeds()
    {
        var db = new TestDb();
        var flaky = new FakeChannel("Email") { FailFirst = 2 };

        await Create(db, flaky).PublishAsync(Created);

        await using var ctx = db.CreateDbContext();
        var row = await ctx.Notifications.SingleAsync();
        Assert.Equal(NotificationStatus.Sent, row.Status);
        Assert.Equal(3, row.Attempts);
        Assert.Null(row.ErrorMessage);
    }

    [Fact]
    public async Task Manual_retry_delivers_a_previously_failed_notification()
    {
        var db = new TestDb();
        var channel = new FakeChannel("Email") { FailFirst = 3 };    // all 3 automatic attempts fail
        var service = Create(db, channel);

        await service.PublishAsync(Created);
        int id;
        await using (var ctx = db.CreateDbContext())
            id = (await ctx.Notifications.SingleAsync()).Id;

        var status = await service.RetryAsync(id);

        Assert.Equal(NotificationStatus.Sent, status);
    }

    [Fact]
    public async Task Adding_a_new_channel_needs_no_change_to_the_service()
    {
        var db = new TestDb();
        var sms = new FakeChannel("Sms");                            // a brand-new channel

        await Create(db, new FakeChannel("Email"), new FakeChannel("InApp"), sms).PublishAsync(Created);

        await using var ctx = db.CreateDbContext();
        Assert.Equal(3, await ctx.Notifications.CountAsync());
        Assert.Equal(1, sms.Calls);
    }
}
