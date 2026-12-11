using System.ComponentModel.DataAnnotations;
using EmployeeManagement.Web.Services.Locations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EmployeeManagement.Web.ViewModels;

public class EmployeeFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Employee Name")]
    [Required(ErrorMessage = "Employee name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 100 characters.")]
    [RegularExpression(@"^[A-Za-z\u00C0-\u024F][A-Za-z\u00C0-\u024F .'\-]*$",
        ErrorMessage = "Name may contain only letters, spaces, dots, apostrophes and hyphens.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Email Address")]
    [Required(ErrorMessage = "Email address is required.")]
    [StringLength(256, ErrorMessage = "Email cannot exceed 256 characters.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Department")]
    [Required(ErrorMessage = "Please select a department.")]
    public int? DepartmentId { get; set; }

    [Required(ErrorMessage = "Pincode is required.")]
    [RegularExpression(@"^[1-9][0-9]{5}$", ErrorMessage = "Pincode must be a valid 6-digit number.")]
    public string Pincode { get; set; } = string.Empty;

    /// <summary>The selected city/locality. State and Country are derived from it on the server.</summary>
    [Display(Name = "City")]
    [Required(ErrorMessage = "Please select a city.")]
    public int? LocationId { get; set; }

    // Display only - always re-derived server side, never trusted from the client.
    public string? StateName { get; set; }
    public string? CountryName { get; set; }

    [Display(Name = "Photo")]
    public IFormFile? Photo { get; set; }

    public string? ExistingPhotoFileName { get; set; }
    public bool RemovePhoto { get; set; }

    public List<ExperienceViewModel> Experiences { get; set; } = new();

    [ValidateNever] public List<SelectListItem> Departments { get; set; } = new();
    [ValidateNever] public List<LocationOption> CityOptions { get; set; } = new();
}
