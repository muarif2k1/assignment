using EmployeeManagement.Web.Data;
using EmployeeManagement.Web.Notifications;
using EmployeeManagement.Web.Services.Employees;
using EmployeeManagement.Web.Services.Locations;
using EmployeeManagement.Web.Services.Photos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    // Every POST requires an anti-forgery token.
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    // We declare required-ness explicitly with [Required]; don't turn every non-nullable string into "required".
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});

// ---- Database (EF Core + SQL Server) ----
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

// The factory gives the notification subsystem its own, isolated DbContext;
// the scoped DbContext used by the rest of the app is created from the same factory/options.
builder.Services.AddDbContextFactory<AppDbContext>(options =>
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));
builder.Services.AddScoped(sp => sp.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext());

// ---- Options ----
builder.Services.Configure<PhotoOptions>(builder.Configuration.GetSection(PhotoOptions.SectionName));
builder.Services.Configure<LocationOptions>(builder.Configuration.GetSection(LocationOptions.SectionName));

// ---- Application services ----
builder.Services.AddSingleton<IPhotoStorage, PhotoStorage>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<ILocationService, LocationService>();
builder.Services.AddHttpClient<IExternalPincodeClient, IndiaPostPincodeClient>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<LocationOptions>>().Value;
    client.BaseAddress = new Uri(options.ExternalLookupBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(options.ExternalLookupTimeoutSeconds);
});

// ---- Notification system (Observer + Strategy; see README) ----
builder.Services.AddNotifications(builder.Configuration);

var app = builder.Build();

await DatabaseInitializer.InitializeAsync(app.Services, app.Logger);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/HttpStatus", "?code={0}");
app.UseHttpsRedirection();

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "SAMEORIGIN";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Employees}/{action=Index}/{id?}");

app.Run();

public partial class Program
{
}
