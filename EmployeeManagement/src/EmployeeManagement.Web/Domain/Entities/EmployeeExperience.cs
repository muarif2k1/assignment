namespace EmployeeManagement.Web.Domain.Entities;

public class EmployeeExperience
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public string CompanyName { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }

    /// <summary>Null means the person still works there.</summary>
    public DateOnly? EndDate { get; set; }
    public string JobDescription { get; set; } = string.Empty;
}
