using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Web.ViewModels;

public class ExperienceViewModel : IValidatableObject
{
    public static readonly DateOnly EarliestAllowedDate = new(1950, 1, 1);

    /// <summary>0 for a newly added row; the database id for an existing record being edited.</summary>
    public int Id { get; set; }

    [Required(ErrorMessage = "Company name is required.")]
    [StringLength(150, ErrorMessage = "Company name cannot exceed 150 characters.")]
    public string CompanyName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Designation is required.")]
    [StringLength(100, ErrorMessage = "Designation cannot exceed 100 characters.")]
    public string Designation { get; set; } = string.Empty;

    [Required(ErrorMessage = "Start date is required.")]
    public DateOnly? StartDate { get; set; }

    /// <summary>Optional: leave empty for a current job.</summary>
    public DateOnly? EndDate { get; set; }

    [Required(ErrorMessage = "Job description is required.")]
    [StringLength(1000, ErrorMessage = "Job description cannot exceed 1000 characters.")]
    public string JobDescription { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        if (StartDate is { } start)
        {
            if (start > today)
                yield return new ValidationResult("Start date cannot be in the future.", new[] { nameof(StartDate) });
            else if (start < EarliestAllowedDate)
                yield return new ValidationResult("Start date is not valid.", new[] { nameof(StartDate) });
        }

        if (EndDate is { } end)
        {
            if (end > today)
                yield return new ValidationResult("End date cannot be in the future.", new[] { nameof(EndDate) });
            else if (StartDate is { } s && end < s)
                yield return new ValidationResult("End date cannot be earlier than the start date.", new[] { nameof(EndDate) });
        }
    }
}

/// <summary>Model for the experience-row partial; Index is a string so the JS template can use a placeholder.</summary>
public sealed record ExperienceRowModel(string Index, ExperienceViewModel Item);
