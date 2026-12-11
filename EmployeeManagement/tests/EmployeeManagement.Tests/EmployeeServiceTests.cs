using EmployeeManagement.Web.Domain;
using EmployeeManagement.Web.Data;
using EmployeeManagement.Web.Services.Common;
using EmployeeManagement.Web.Services.Employees;
using EmployeeManagement.Web.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EmployeeManagement.Tests;

public class EmployeeServiceTests
{
    private sealed class Harness
    {
        public TestDb Db { get; } = new();
        public FakePhotoStorage Photos { get; } = new();
        public RecordingNotificationService Notifications { get; } = new();
        public AppDbContext Context { get; }
        public EmployeeService Service { get; }

        public Harness()
        {
            Context = Db.CreateDbContext();
            Service = new EmployeeService(Context, Photos, Notifications, NullLogger<EmployeeService>.Instance);
        }

        // Seeded location 1 = pincode 400001 / "Fort"; department 1 = Engineering.
        public static EmployeeFormViewModel Form(string name = "Asha Rao", string email = "asha@example.com") => new()
        {
            Name = name,
            Email = email,
            DepartmentId = 1,
            Pincode = "400001",
            LocationId = 1
        };

        public async Task<int> AddAsync(string name, string email, int departmentId = 1)
        {
            var form = Form(name, email);
            form.DepartmentId = departmentId;
            var result = await Service.CreateAsync(form);
            Assert.True(result.Succeeded);
            return result.Value;
        }
    }

    private static ExperienceViewModel Experience(string company, int id = 0) => new()
    {
        Id = id,
        CompanyName = company,
        Designation = "Developer",
        StartDate = new DateOnly(2018, 1, 1),
        EndDate = new DateOnly(2020, 1, 1),
        JobDescription = "Built things"
    };

    // ------------------------------------------------------------------ create

    [Fact]
    public async Task Create_saves_employee_with_experiences_and_raises_event()
    {
        var h = new Harness();
        var form = Harness.Form();
        form.Experiences.Add(Experience("Acme"));
        form.Experiences.Add(Experience("Globex"));

        var result = await h.Service.CreateAsync(form);

        Assert.True(result.Succeeded);
        var saved = await h.Db.CreateDbContext().Employees.Include(e => e.Experiences).SingleAsync();
        Assert.Equal("asha@example.com", saved.Email);
        Assert.Equal(2, saved.Experiences.Count);
        Assert.Single(h.Notifications.Events, e => e.Type == NotificationEventType.EmployeeCreated);
    }

    [Fact]
    public async Task Create_rejects_duplicate_email_case_insensitively()
    {
        var h = new Harness();
        await h.AddAsync("First", "dup@example.com");

        var result = await h.Service.CreateAsync(Harness.Form("Second", "  DUP@Example.com "));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, e => e.Field == nameof(EmployeeFormViewModel.Email));
    }

    [Fact]
    public async Task Create_rejects_city_that_does_not_belong_to_pincode()
    {
        var h = new Harness();
        var form = Harness.Form();
        form.Pincode = "560001";           // location 1 belongs to 400001

        var result = await h.Service.CreateAsync(form);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, e => e.Field == nameof(EmployeeFormViewModel.LocationId));
    }

    [Fact]
    public async Task Create_rejects_invalid_photo_and_saves_nothing()
    {
        var h = new Harness { };
        h.Photos.ValidationError = "Only JPG, JPEG and PNG images are allowed.";
        var form = Harness.Form();
        form.Photo = new FormFile(new MemoryStream(new byte[] { 1, 2, 3 }), 0, 3, "Photo", "x.gif");

        var result = await h.Service.CreateAsync(form);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, e => e.Field == nameof(EmployeeFormViewModel.Photo));
        Assert.Empty(h.Photos.Saved);
        Assert.Equal(0, await h.Db.CreateDbContext().Employees.CountAsync());
    }

    [Fact]
    public async Task Notification_failure_does_not_undo_a_saved_employee()
    {
        var h = new Harness();
        h.Notifications.ThrowOnPublish = true;

        var result = await h.Service.CreateAsync(Harness.Form());

        Assert.True(result.Succeeded);                                   // operation still succeeds
        Assert.Equal(1, await h.Db.CreateDbContext().Employees.CountAsync());   // and the row is there
    }

    // ------------------------------------------------------------------ update

    [Fact]
    public async Task Update_adds_edits_and_removes_experiences()
    {
        var h = new Harness();
        var form = Harness.Form();
        form.Experiences.Add(Experience("Keep"));
        form.Experiences.Add(Experience("Remove"));
        var id = (await h.Service.CreateAsync(form)).Value;

        var edit = await h.Service.GetForEditAsync(id);
        Assert.NotNull(edit);
        var keep = edit!.Experiences.Single(x => x.CompanyName == "Keep");
        keep.CompanyName = "Keep (renamed)";                                  // edit
        edit.Experiences.RemoveAll(x => x.CompanyName == "Remove");           // remove
        edit.Experiences.Add(Experience("Brand New"));                        // add

        var result = await h.Service.UpdateAsync(edit);

        Assert.True(result.Succeeded);
        var names = (await h.Db.CreateDbContext().EmployeeExperiences.Where(x => x.EmployeeId == id).ToListAsync())
            .Select(x => x.CompanyName).OrderBy(x => x).ToList();
        Assert.Equal(new[] { "Brand New", "Keep (renamed)" }, names);
        Assert.Contains(h.Notifications.Events, e => e.Type == NotificationEventType.EmployeeUpdated);
    }

    [Fact]
    public async Task Update_replaces_photo_and_deletes_the_old_file()
    {
        var h = new Harness();
        var form = Harness.Form();
        form.Photo = new FormFile(new MemoryStream(new byte[] { 1 }), 0, 1, "Photo", "a.jpg");
        var id = (await h.Service.CreateAsync(form)).Value;
        var firstPhoto = h.Photos.Saved.Single();

        var edit = (await h.Service.GetForEditAsync(id))!;
        edit.Photo = new FormFile(new MemoryStream(new byte[] { 2 }), 0, 1, "Photo", "b.jpg");
        var result = await h.Service.UpdateAsync(edit);

        Assert.True(result.Succeeded);
        Assert.Equal(2, h.Photos.Saved.Count);
        Assert.Contains(firstPhoto, h.Photos.Deleted);
        var stored = await h.Db.CreateDbContext().Employees.SingleAsync();
        Assert.Equal(h.Photos.Saved[1], stored.PhotoFileName);
    }

    [Fact]
    public async Task Update_rejects_experience_ids_of_another_employee()
    {
        var h = new Harness();
        var a = Harness.Form("A One", "a@example.com");
        a.Experiences.Add(Experience("A-Co"));
        var aId = (await h.Service.CreateAsync(a)).Value;
        var bId = await h.AddAsync("B Two", "b@example.com");

        var aExperienceId = (await h.Db.CreateDbContext().EmployeeExperiences.SingleAsync(x => x.EmployeeId == aId)).Id;
        var editB = (await h.Service.GetForEditAsync(bId))!;
        editB.Experiences.Add(Experience("Hijack", aExperienceId));

        var result = await h.Service.UpdateAsync(editB);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Update_of_unknown_employee_is_not_found()
    {
        var h = new Harness();
        var form = Harness.Form();
        form.Id = 999;

        var result = await h.Service.UpdateAsync(form);

        Assert.True(result.IsNotFound);
    }

    // ------------------------------------------------------------------ delete

    [Fact]
    public async Task Delete_removes_employee_experiences_and_photo_and_raises_event()
    {
        var h = new Harness();
        var form = Harness.Form();
        form.Experiences.Add(Experience("Acme"));
        form.Photo = new FormFile(new MemoryStream(new byte[] { 1 }), 0, 1, "Photo", "a.jpg");
        var id = (await h.Service.CreateAsync(form)).Value;

        var result = await h.Service.DeleteAsync(id);

        Assert.True(result.Succeeded);
        await using var ctx = h.Db.CreateDbContext();
        Assert.Equal(0, await ctx.Employees.CountAsync());
        Assert.Equal(0, await ctx.EmployeeExperiences.CountAsync());
        Assert.Contains(h.Photos.Saved.Single(), h.Photos.Deleted);
        Assert.Contains(h.Notifications.Events, e => e.Type == NotificationEventType.EmployeeDeleted);
    }

    // ------------------------------------------------------------------ listing

    [Fact]
    public async Task Listing_supports_partial_name_search_department_filter_and_paging()
    {
        var h = new Harness();
        for (var i = 1; i <= 25; i++)
            await h.AddAsync($"Alex Person{i:00}", $"alex{i}@example.com", departmentId: i <= 15 ? 1 : 2);
        await h.AddAsync("Zed Other", "zed@example.com", departmentId: 1);

        var all = await h.Service.GetPagedAsync(new EmployeeListQuery { PageSize = 10 });
        Assert.Equal(26, all.TotalCount);
        Assert.Equal(10, all.Items.Count);
        Assert.Equal(3, all.TotalPages);

        var search = await h.Service.GetPagedAsync(new EmployeeListQuery { Search = "ex Per", PageSize = 50 });
        Assert.Equal(25, search.TotalCount);

        var combined = await h.Service.GetPagedAsync(new EmployeeListQuery { Search = "Alex", DepartmentId = 2, PageSize = 10 });
        Assert.Equal(10, combined.TotalCount);

        var lastPage = await h.Service.GetPagedAsync(new EmployeeListQuery { Page = 3, PageSize = 10 });
        Assert.Equal(6, lastPage.Items.Count);

        var clamped = await h.Service.GetPagedAsync(new EmployeeListQuery { Page = 99, PageSize = 10 });
        Assert.Equal(3, clamped.Page);

        var badSize = await h.Service.GetPagedAsync(new EmployeeListQuery { PageSize = 1000 });
        Assert.Equal(10, badSize.PageSize);
    }
}
