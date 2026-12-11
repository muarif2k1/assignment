using System.ComponentModel.DataAnnotations;
using EmployeeManagement.Web.ViewModels;

namespace EmployeeManagement.Tests;

public class ExperienceViewModelTests
{
    private static List<ValidationResult> Run(ExperienceViewModel model) =>
        model.Validate(new ValidationContext(model)).ToList();

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    [Fact]
    public void Valid_range_passes() =>
        Assert.Empty(Run(new ExperienceViewModel { StartDate = Today.AddYears(-3), EndDate = Today.AddYears(-1) }));

    [Fact]
    public void Open_ended_current_job_passes() =>
        Assert.Empty(Run(new ExperienceViewModel { StartDate = Today.AddYears(-1), EndDate = null }));

    [Fact]
    public void End_before_start_fails()
    {
        var errors = Run(new ExperienceViewModel { StartDate = Today.AddYears(-1), EndDate = Today.AddYears(-2) });
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(ExperienceViewModel.EndDate)));
    }

    [Fact]
    public void Future_start_fails()
    {
        var errors = Run(new ExperienceViewModel { StartDate = Today.AddDays(5) });
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(ExperienceViewModel.StartDate)));
    }

    [Fact]
    public void Future_end_fails()
    {
        var errors = Run(new ExperienceViewModel { StartDate = Today.AddYears(-1), EndDate = Today.AddDays(5) });
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(ExperienceViewModel.EndDate)));
    }
}
