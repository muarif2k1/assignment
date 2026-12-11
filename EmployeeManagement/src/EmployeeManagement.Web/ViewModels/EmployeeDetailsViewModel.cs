namespace EmployeeManagement.Web.ViewModels;

public sealed class EmployeeDetailsViewModel
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Department { get; init; } = string.Empty;
    public string Pincode { get; init; } = string.Empty;
    public string City { get; init; } = string.Empty;
    public string State { get; init; } = string.Empty;
    public string Country { get; init; } = string.Empty;
    public string? PhotoFileName { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? UpdatedAtUtc { get; init; }
    public List<ExperienceDetail> Experiences { get; init; } = new();
}

public sealed class ExperienceDetail
{
    public string CompanyName { get; init; } = string.Empty;
    public string Designation { get; init; } = string.Empty;
    public DateOnly StartDate { get; init; }
    public DateOnly? EndDate { get; init; }
    public string JobDescription { get; init; } = string.Empty;
}
