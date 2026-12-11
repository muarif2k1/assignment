using EmployeeManagement.Web.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<State> States => Set<State>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<EmployeeExperience> EmployeeExperiences => Set<EmployeeExperience>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Department>(e =>
        {
            e.Property(x => x.Name).IsRequired().HasMaxLength(100);
            e.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<Country>(e =>
        {
            e.Property(x => x.Name).IsRequired().HasMaxLength(100);
            e.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<State>(e =>
        {
            e.Property(x => x.Name).IsRequired().HasMaxLength(100);
            e.HasIndex(x => new { x.CountryId, x.Name }).IsUnique();
            e.HasOne(x => x.Country).WithMany(c => c.States)
                .HasForeignKey(x => x.CountryId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Location>(e =>
        {
            e.Property(x => x.Pincode).IsRequired().HasMaxLength(6);
            e.Property(x => x.City).IsRequired().HasMaxLength(150);
            // Leading column is Pincode, so this index also serves the pincode lookup.
            e.HasIndex(x => new { x.Pincode, x.City }).IsUnique();
            e.HasOne(x => x.State).WithMany(s => s.Locations)
                .HasForeignKey(x => x.StateId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Employee>(e =>
        {
            e.Property(x => x.Name).IsRequired().HasMaxLength(100);
            e.Property(x => x.Email).IsRequired().HasMaxLength(256);
            e.Property(x => x.PhotoFileName).HasMaxLength(100);
            e.HasIndex(x => x.Email).IsUnique();          // uniqueness enforced by the database too
            e.HasIndex(x => x.Name);                      // supports name search / ordering
            e.HasOne(x => x.Department).WithMany(d => d.Employees)
                .HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Location).WithMany(l => l.Employees)
                .HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EmployeeExperience>(e =>
        {
            e.ToTable(t => t.HasCheckConstraint("CK_EmployeeExperiences_Dates",
                "[EndDate] IS NULL OR [EndDate] >= [StartDate]"));
            e.Property(x => x.CompanyName).IsRequired().HasMaxLength(150);
            e.Property(x => x.Designation).IsRequired().HasMaxLength(100);
            e.Property(x => x.JobDescription).IsRequired().HasMaxLength(1000);
            e.Property(x => x.StartDate).HasColumnType("date");
            e.Property(x => x.EndDate).HasColumnType("date");
            // Deleting an employee removes their experience rows.
            e.HasOne(x => x.Employee).WithMany(emp => emp.Experiences)
                .HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Notification>(e =>
        {
            e.Property(x => x.EventType).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Channel).IsRequired().HasMaxLength(30);
            e.Property(x => x.Recipient).IsRequired().HasMaxLength(256);
            e.Property(x => x.Subject).IsRequired().HasMaxLength(200);
            e.Property(x => x.Message).IsRequired().HasMaxLength(2000);
            e.Property(x => x.ErrorMessage).HasMaxLength(1000);
            e.Property(x => x.EmployeeName).HasMaxLength(100);
            e.HasIndex(x => new { x.Channel, x.Status, x.IsRead });
            e.HasIndex(x => x.CreatedAtUtc);
        });

        SeedData.Apply(modelBuilder);
    }
}
