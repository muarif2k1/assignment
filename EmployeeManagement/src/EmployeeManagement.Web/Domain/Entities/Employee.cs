namespace EmployeeManagement.Web.Domain.Entities;

public class Employee
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    /// <summary>Selected city/locality (carries pincode, state and country through its relations).</summary>
    public int LocationId { get; set; }
    public Location Location { get; set; } = null!;

    /// <summary>Generated, server-side file name of the stored photo (never the client's file name).</summary>
    public string? PhotoFileName { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<EmployeeExperience> Experiences { get; set; } = new List<EmployeeExperience>();
}
