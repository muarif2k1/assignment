using EmployeeManagement.Web.Services.Common;
using EmployeeManagement.Web.ViewModels;

namespace EmployeeManagement.Web.Services.Employees;

public sealed record EmployeePhoto(Stream Content, string ContentType);

public interface IEmployeeService
{
    Task<PagedResult<EmployeeListItem>> GetPagedAsync(EmployeeListQuery query, CancellationToken ct = default);
    Task<List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem>> GetDepartmentOptionsAsync(int? selectedId, CancellationToken ct = default);

    Task<EmployeeDetailsViewModel?> GetDetailsAsync(int id, CancellationToken ct = default);
    Task<EmployeeFormViewModel?> GetForEditAsync(int id, CancellationToken ct = default);

    /// <summary>Fills the dropdown data (departments, cities for the pincode) of a form model.</summary>
    Task PopulateLookupsAsync(EmployeeFormViewModel model, CancellationToken ct = default);

    Task<ServiceResult<int>> CreateAsync(EmployeeFormViewModel model, CancellationToken ct = default);
    Task<ServiceResult<int>> UpdateAsync(EmployeeFormViewModel model, CancellationToken ct = default);
    Task<ServiceResult<string>> DeleteAsync(int id, CancellationToken ct = default);

    Task<EmployeePhoto?> GetPhotoAsync(int id, CancellationToken ct = default);
}
