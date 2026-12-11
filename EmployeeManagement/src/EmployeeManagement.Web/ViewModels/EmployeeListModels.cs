using EmployeeManagement.Web.Services.Common;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EmployeeManagement.Web.ViewModels;

public class EmployeeListQuery
{
    public string? Search { get; set; }
    public int? DepartmentId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class EmployeeListItem
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Department { get; init; } = string.Empty;
    public string City { get; init; } = string.Empty;
    public string State { get; init; } = string.Empty;
    public string? PhotoFileName { get; init; }
}

public sealed class EmployeeIndexViewModel
{
    public EmployeeListQuery Query { get; init; } = new();
    public PagedResult<EmployeeListItem> Result { get; init; } = new();
    public List<SelectListItem> Departments { get; init; } = new();
}

public sealed record PagerModel(int Page, int TotalPages, Func<int, string> UrlForPage);
