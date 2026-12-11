using EmployeeManagement.Web.Data;
using EmployeeManagement.Web.Domain;
using EmployeeManagement.Web.Notifications;
using EmployeeManagement.Web.Services.Photos;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Tests;

/// <summary>Shared in-memory database (seeded with the real master data through HasData).</summary>
public sealed class TestDb : IDbContextFactory<AppDbContext>
{
    private readonly DbContextOptions<AppDbContext> _options;

    public TestDb()
    {
        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("tests-" + Guid.NewGuid())
            .Options;

        using var db = CreateDbContext();
        db.Database.EnsureCreated();
    }

    public AppDbContext CreateDbContext() => new(_options);
}

public sealed class FakePhotoStorage : IPhotoStorage
{
    public string? ValidationError { get; set; }
    public List<string> Saved { get; } = new();
    public List<string> Deleted { get; } = new();

    public string? Validate(IFormFile file) => ValidationError;

    public Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        var name = $"{Guid.NewGuid():N}.jpg";
        Saved.Add(name);
        return Task.FromResult(name);
    }

    public void Delete(string? fileName)
    {
        if (fileName is not null) Deleted.Add(fileName);
    }

    public Stream? Open(string fileName) => null;
    public string GetContentType(string fileName) => "image/jpeg";
}

public sealed class RecordingNotificationService : INotificationService
{
    public List<EmployeeEvent> Events { get; } = new();
    public bool ThrowOnPublish { get; set; }

    public Task PublishAsync(EmployeeEvent employeeEvent, CancellationToken cancellationToken = default)
    {
        if (ThrowOnPublish) throw new InvalidOperationException("notification system is down");
        Events.Add(employeeEvent);
        return Task.CompletedTask;
    }

    public Task<NotificationStatus?> RetryAsync(int notificationId, CancellationToken cancellationToken = default) =>
        Task.FromResult<NotificationStatus?>(null);
}

public sealed class FakeChannel : INotificationChannel
{
    public FakeChannel(string name) => Name = name;

    public string Name { get; }
    public int Calls { get; private set; }
    public int FailFirst { get; set; }          // number of initial calls that throw
    public bool AlwaysFail { get; set; }

    public string ResolveRecipient(EmployeeEvent employeeEvent) => employeeEvent.EmployeeEmail;

    public Task SendAsync(NotificationMessage message, CancellationToken cancellationToken)
    {
        Calls++;
        if (AlwaysFail || Calls <= FailFirst)
            throw new InvalidOperationException($"{Name} is unavailable");
        return Task.CompletedTask;
    }
}
