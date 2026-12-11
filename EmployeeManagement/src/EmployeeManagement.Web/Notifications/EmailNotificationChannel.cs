using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace EmployeeManagement.Web.Notifications;

public sealed class EmailNotificationChannel : INotificationChannel
{
    private readonly EmailOptions _options;
    private readonly string _pickupPath;

    public EmailNotificationChannel(IOptions<EmailOptions> options, IWebHostEnvironment environment)
    {
        _options = options.Value;
        _pickupPath = Path.IsPathRooted(_options.PickupDirectory)
            ? _options.PickupDirectory
            : Path.Combine(environment.ContentRootPath, _options.PickupDirectory);
    }

    public string Name => NotificationChannelNames.Email;

    public string ResolveRecipient(EmployeeEvent employeeEvent) => employeeEvent.EmployeeEmail;

    public async Task SendAsync(NotificationMessage message, CancellationToken cancellationToken)
    {
        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(_options.FromName, _options.FromAddress));
        mime.To.Add(MailboxAddress.Parse(message.Recipient));   // throws for a malformed address -> recorded as failure
        mime.Subject = message.Subject;
        mime.Body = new TextPart("plain") { Text = message.Body };

        if (_options.UsePickupDirectory)
        {
            Directory.CreateDirectory(_pickupPath);
            var file = Path.Combine(_pickupPath, $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.eml");
            await using var stream = File.Create(file);
            await mime.WriteToAsync(stream, cancellationToken);
            return;
        }

        if (string.IsNullOrWhiteSpace(_options.Host))
            throw new InvalidOperationException("SMTP host is not configured (Notifications:Email:Host).");

        using var client = new SmtpClient { Timeout = _options.TimeoutSeconds * 1000 };
        await client.ConnectAsync(_options.Host, _options.Port, SecureSocketOptions.Auto, cancellationToken);
        if (!string.IsNullOrEmpty(_options.UserName))
            await client.AuthenticateAsync(_options.UserName, _options.Password, cancellationToken);
        await client.SendAsync(mime, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}
