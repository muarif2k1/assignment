using EmployeeManagement.Web.Data;
using EmployeeManagement.Web.Domain;
using EmployeeManagement.Web.Domain.Entities;
using EmployeeManagement.Web.Notifications;
using EmployeeManagement.Web.Services.Common;
using EmployeeManagement.Web.Services.Locations;
using EmployeeManagement.Web.Services.Photos;
using EmployeeManagement.Web.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Web.Services.Employees;

/// <summary>
/// All employee business logic lives here so controllers stay thin:
/// validation that needs the database, persistence, photo handling, experience synchronisation
/// and raising notification events AFTER the data change has been committed.
/// </summary>
public sealed class EmployeeService : IEmployeeService
{
    private const int MaxExperiences = 20;
    private const string GenericFailure = "The employee could not be saved because of an unexpected error. Please try again.";

    private readonly AppDbContext _db;
    private readonly IPhotoStorage _photos;
    private readonly INotificationService _notifications;
    private readonly ILogger<EmployeeService> _logger;

    public EmployeeService(AppDbContext db, IPhotoStorage photos, INotificationService notifications,
        ILogger<EmployeeService> logger)
    {
        _db = db;
        _photos = photos;
        _notifications = notifications;
        _logger = logger;
    }

    // ------------------------------------------------------------------ queries

    public async Task<PagedResult<EmployeeListItem>> GetPagedAsync(EmployeeListQuery query, CancellationToken ct = default)
    {
        var pageSize = PagingDefaults.NormalizePageSize(query.PageSize);

        IQueryable<Employee> employees = _db.Employees.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            employees = employees.Where(e => e.Name.Contains(term));      // LIKE '%term%' (parameterised & escaped)
        }

        if (query.DepartmentId is > 0)
        {
            var departmentId = query.DepartmentId.Value;
            employees = employees.Where(e => e.DepartmentId == departmentId);
        }

        var total = await employees.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        var page = Math.Clamp(query.Page, 1, totalPages);

        // Server-side paging: only one page of rows (and only the needed columns) leaves the database.
        var items = await employees
            .OrderBy(e => e.Name).ThenBy(e => e.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new EmployeeListItem
            {
                Id = e.Id,
                Name = e.Name,
                Email = e.Email,
                Department = e.Department.Name,
                City = e.Location.City,
                State = e.Location.State.Name,
                PhotoFileName = e.PhotoFileName
            })
            .ToListAsync(ct);

        return new PagedResult<EmployeeListItem>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<List<SelectListItem>> GetDepartmentOptionsAsync(int? selectedId, CancellationToken ct = default)
    {
        var departments = await _db.Departments.AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new { d.Id, d.Name })
            .ToListAsync(ct);

        return departments
            .Select(d => new SelectListItem(d.Name, d.Id.ToString(), d.Id == selectedId))
            .ToList();
    }

    public Task<EmployeeDetailsViewModel?> GetDetailsAsync(int id, CancellationToken ct = default) =>
        _db.Employees.AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new EmployeeDetailsViewModel
            {
                Id = e.Id,
                Name = e.Name,
                Email = e.Email,
                Department = e.Department.Name,
                Pincode = e.Location.Pincode,
                City = e.Location.City,
                State = e.Location.State.Name,
                Country = e.Location.State.Country.Name,
                PhotoFileName = e.PhotoFileName,
                CreatedAtUtc = e.CreatedAtUtc,
                UpdatedAtUtc = e.UpdatedAtUtc,
                Experiences = e.Experiences
                    .OrderByDescending(x => x.StartDate)
                    .Select(x => new ExperienceDetail
                    {
                        CompanyName = x.CompanyName,
                        Designation = x.Designation,
                        StartDate = x.StartDate,
                        EndDate = x.EndDate,
                        JobDescription = x.JobDescription
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(ct);

    public async Task<EmployeeFormViewModel?> GetForEditAsync(int id, CancellationToken ct = default)
    {
        var employee = await _db.Employees.AsNoTracking()
            .Include(e => e.Location)
            .Include(e => e.Experiences)
            .FirstOrDefaultAsync(e => e.Id == id, ct);

        if (employee is null)
            return null;

        var model = new EmployeeFormViewModel
        {
            Id = employee.Id,
            Name = employee.Name,
            Email = employee.Email,
            DepartmentId = employee.DepartmentId,
            Pincode = employee.Location.Pincode,
            LocationId = employee.LocationId,
            ExistingPhotoFileName = employee.PhotoFileName,
            Experiences = employee.Experiences
                .OrderBy(x => x.StartDate)
                .Select(x => new ExperienceViewModel
                {
                    Id = x.Id,
                    CompanyName = x.CompanyName,
                    Designation = x.Designation,
                    StartDate = x.StartDate,
                    EndDate = x.EndDate,
                    JobDescription = x.JobDescription
                })
                .ToList()
        };

        await PopulateLookupsAsync(model, ct);
        return model;
    }

    public async Task PopulateLookupsAsync(EmployeeFormViewModel model, CancellationToken ct = default)
    {
        model.Departments = await GetDepartmentOptionsAsync(model.DepartmentId, ct);

        model.CityOptions = new List<LocationOption>();
        if (PincodeFormat.IsValid(model.Pincode))
        {
            var pincode = model.Pincode.Trim();
            model.CityOptions = await _db.Locations.AsNoTracking()
                .Where(l => l.Pincode == pincode)
                .OrderBy(l => l.City)
                .Select(l => new LocationOption
                {
                    Id = l.Id,
                    City = l.City,
                    State = l.State.Name,
                    Country = l.State.Country.Name
                })
                .ToListAsync(ct);
        }

        var selected = model.CityOptions.FirstOrDefault(o => o.Id == model.LocationId);
        model.StateName = selected?.State;
        model.CountryName = selected?.Country;
    }

    public async Task<EmployeePhoto?> GetPhotoAsync(int id, CancellationToken ct = default)
    {
        var fileName = await _db.Employees.AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => e.PhotoFileName)
            .FirstOrDefaultAsync(ct);

        if (string.IsNullOrEmpty(fileName))
            return null;

        var stream = _photos.Open(fileName);
        return stream is null ? null : new EmployeePhoto(stream, _photos.GetContentType(fileName));
    }

    // ------------------------------------------------------------------ commands

    public async Task<ServiceResult<int>> CreateAsync(EmployeeFormViewModel model, CancellationToken ct = default)
    {
        var email = NormalizeEmail(model.Email);

        var errors = await ValidateAsync(model, email, excludeEmployeeId: 0, ct);
        if (errors.Count > 0)
            return ServiceResult<int>.Failure(errors);

        string? photoName = null;
        try
        {
            if (HasNewPhoto(model))
                photoName = await _photos.SaveAsync(model.Photo!, ct);

            var employee = new Employee
            {
                Name = model.Name.Trim(),
                Email = email,
                DepartmentId = model.DepartmentId!.Value,
                LocationId = model.LocationId!.Value,
                PhotoFileName = photoName,
                CreatedAtUtc = DateTime.UtcNow,
                Experiences = model.Experiences.Select(ToEntity).ToList()
            };

            _db.Employees.Add(employee);
            await _db.SaveChangesAsync(ct);

            await PublishSafelyAsync(NotificationEventType.EmployeeCreated, employee);
            return ServiceResult<int>.Success(employee.Id);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _photos.Delete(photoName);          // do not leave an orphan file behind
            return HandleSaveFailure<int>(ex, "create");
        }
    }

    public async Task<ServiceResult<int>> UpdateAsync(EmployeeFormViewModel model, CancellationToken ct = default)
    {
        var employee = await _db.Employees
            .Include(e => e.Experiences)
            .FirstOrDefaultAsync(e => e.Id == model.Id, ct);

        if (employee is null)
            return ServiceResult<int>.NotFound();

        var email = NormalizeEmail(model.Email);
        var errors = await ValidateAsync(model, email, employee.Id, ct);

        // Experiences that claim an id must belong to THIS employee (blocks tampered posts).
        var ownedIds = employee.Experiences.Select(x => x.Id).ToHashSet();
        if (model.Experiences.Any(x => x.Id != 0 && !ownedIds.Contains(x.Id)))
            errors.Add(new ServiceError(string.Empty, "One of the experience records is invalid. Please reload the page and try again."));

        if (errors.Count > 0)
            return ServiceResult<int>.Failure(errors);

        string? newPhoto = null;
        var oldPhoto = employee.PhotoFileName;

        try
        {
            if (HasNewPhoto(model))
                newPhoto = await _photos.SaveAsync(model.Photo!, ct);

            employee.Name = model.Name.Trim();
            employee.Email = email;
            employee.DepartmentId = model.DepartmentId!.Value;
            employee.LocationId = model.LocationId!.Value;
            employee.UpdatedAtUtc = DateTime.UtcNow;

            if (newPhoto is not null)
                employee.PhotoFileName = newPhoto;                   // replacement
            else if (model.RemovePhoto)
                employee.PhotoFileName = null;                       // explicit removal

            SyncExperiences(employee, model.Experiences);

            await _db.SaveChangesAsync(ct);

            if (employee.PhotoFileName != oldPhoto)
                _photos.Delete(oldPhoto);                            // only after the DB change is committed

            await PublishSafelyAsync(NotificationEventType.EmployeeUpdated, employee);
            return ServiceResult<int>.Success(employee.Id);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _photos.Delete(newPhoto);
            return HandleSaveFailure<int>(ex, "update");
        }
    }

    public async Task<ServiceResult<string>> DeleteAsync(int id, CancellationToken ct = default)
    {
        var employee = await _db.Employees
            .Include(e => e.Experiences)
            .FirstOrDefaultAsync(e => e.Id == id, ct);

        if (employee is null)
            return ServiceResult<string>.NotFound();

        try
        {
            var photo = employee.PhotoFileName;

            _db.Employees.Remove(employee);                          // experiences are removed by cascade
            await _db.SaveChangesAsync(ct);

            _photos.Delete(photo);
            await PublishSafelyAsync(NotificationEventType.EmployeeDeleted, employee);
            return ServiceResult<string>.Success(employee.Name);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to delete employee {EmployeeId}", id);
            return ServiceResult<string>.Failure(string.Empty, "The employee could not be deleted. Please try again.");
        }
    }

    // ------------------------------------------------------------------ helpers

    private async Task<List<ServiceError>> ValidateAsync(EmployeeFormViewModel model, string email, int excludeEmployeeId, CancellationToken ct)
    {
        var errors = new List<ServiceError>();

        if (await _db.Employees.AnyAsync(e => e.Email == email && e.Id != excludeEmployeeId, ct))
            errors.Add(new ServiceError(nameof(model.Email), "An employee with this email address already exists."));

        var departmentId = model.DepartmentId ?? 0;
        if (!await _db.Departments.AnyAsync(d => d.Id == departmentId, ct))
            errors.Add(new ServiceError(nameof(model.DepartmentId), "The selected department does not exist."));

        // The chosen city must really belong to the typed pincode (prevents tampered / stale form posts).
        var locationId = model.LocationId ?? 0;
        var pincode = (model.Pincode ?? string.Empty).Trim();
        if (!await _db.Locations.AnyAsync(l => l.Id == locationId && l.Pincode == pincode, ct))
            errors.Add(new ServiceError(nameof(model.LocationId), "The selected city does not match the entered pincode."));

        if (model.Experiences.Count > MaxExperiences)
            errors.Add(new ServiceError(string.Empty, $"You can add at most {MaxExperiences} experience records."));

        if (HasNewPhoto(model))
        {
            var photoError = _photos.Validate(model.Photo!);
            if (photoError is not null)
                errors.Add(new ServiceError(nameof(model.Photo), photoError));
        }

        return errors;
    }

    /// <summary>Applies add / edit / remove of experience rows against the tracked employee.</summary>
    private void SyncExperiences(Employee employee, IReadOnlyCollection<ExperienceViewModel> submitted)
    {
        var submittedIds = submitted.Where(x => x.Id != 0).Select(x => x.Id).ToHashSet();

        // removed in the UI -> delete
        var removed = employee.Experiences.Where(x => !submittedIds.Contains(x.Id)).ToList();
        _db.EmployeeExperiences.RemoveRange(removed);

        foreach (var item in submitted)
        {
            if (item.Id == 0)
            {
                employee.Experiences.Add(ToEntity(item));            // added
                continue;
            }

            var existing = employee.Experiences.First(x => x.Id == item.Id);   // edited
            existing.CompanyName = item.CompanyName.Trim();
            existing.Designation = item.Designation.Trim();
            existing.StartDate = item.StartDate!.Value;
            existing.EndDate = item.EndDate;
            existing.JobDescription = item.JobDescription.Trim();
        }
    }

    private static EmployeeExperience ToEntity(ExperienceViewModel x) => new()
    {
        CompanyName = x.CompanyName.Trim(),
        Designation = x.Designation.Trim(),
        StartDate = x.StartDate!.Value,
        EndDate = x.EndDate,
        JobDescription = x.JobDescription.Trim()
    };

    private static bool HasNewPhoto(EmployeeFormViewModel model) => model.Photo is { Length: > 0 };

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private ServiceResult<T> HandleSaveFailure<T>(Exception ex, string operation)
    {
        if (ex is DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } })
        {
            // Lost a race with another request that used the same email (unique index).
            return ServiceResult<T>.Failure(nameof(EmployeeFormViewModel.Email), "An employee with this email address already exists.");
        }

        _logger.LogError(ex, "Failed to {Operation} employee", operation);
        return ServiceResult<T>.Failure(string.Empty, GenericFailure);
    }

    /// <summary>
    /// Raises the notification event after the change is committed. Any failure is logged and swallowed:
    /// a notification problem must never undo or fail an employee operation that already succeeded.
    /// </summary>
    private async Task PublishSafelyAsync(NotificationEventType type, Employee employee)
    {
        try
        {
            var employeeEvent = new EmployeeEvent(type, employee.Id, employee.Name, employee.Email, DateTime.UtcNow);
            await _notifications.PublishAsync(employeeEvent, CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Publishing {EventType} notification for employee {EmployeeId} failed", type, employee.Id);
        }
    }
}
