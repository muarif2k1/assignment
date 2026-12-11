using EmployeeManagement.Web.Services.Common;
using EmployeeManagement.Web.Services.Employees;
using EmployeeManagement.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Web.Controllers;

/// <summary>Thin controller: binds input, delegates to IEmployeeService, chooses the view / redirect.</summary>
public class EmployeesController : Controller
{
    private const int MaxRequestBytes = 5 * 1024 * 1024;   // hard cap for the whole multipart request

    private readonly IEmployeeService _employees;

    public EmployeesController(IEmployeeService employees) => _employees = employees;

    // ---------------------------------------------------------------- list

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] EmployeeListQuery query, CancellationToken ct)
    {
        var result = await _employees.GetPagedAsync(query, ct);

        // Reflect the normalised paging values back so links / dropdowns stay consistent.
        query.Page = result.Page;
        query.PageSize = result.PageSize;

        var model = new EmployeeIndexViewModel
        {
            Query = query,
            Result = result,
            Departments = await _employees.GetDepartmentOptionsAsync(query.DepartmentId, ct)
        };

        return View(model);
    }

    // ---------------------------------------------------------------- details

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var model = await _employees.GetDetailsAsync(id, ct);
        return model is null ? NotFound() : View(model);
    }

    // ---------------------------------------------------------------- create

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        var model = new EmployeeFormViewModel();
        await _employees.PopulateLookupsAsync(model, ct);
        return View(model);
    }

    [HttpPost]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<IActionResult> Create(EmployeeFormViewModel model, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var result = await _employees.CreateAsync(model, ct);
            if (result.Succeeded)
            {
                TempData["Success"] = $"Employee '{model.Name.Trim()}' was created successfully.";
                return RedirectToAction(nameof(Details), new { id = result.Value });
            }

            AddErrors(result.Errors);
        }

        await _employees.PopulateLookupsAsync(model, ct);
        return View(model);
    }

    // ---------------------------------------------------------------- edit

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var model = await _employees.GetForEditAsync(id, ct);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<IActionResult> Edit(int id, EmployeeFormViewModel model, CancellationToken ct)
    {
        if (id != model.Id)
            return BadRequest();

        if (ModelState.IsValid)
        {
            var result = await _employees.UpdateAsync(model, ct);
            if (result.IsNotFound)
                return NotFound();

            if (result.Succeeded)
            {
                TempData["Success"] = $"Employee '{model.Name.Trim()}' was updated successfully.";
                return RedirectToAction(nameof(Details), new { id });
            }

            AddErrors(result.Errors);
        }

        await _employees.PopulateLookupsAsync(model, ct);
        return View(model);
    }

    // ---------------------------------------------------------------- delete

    [HttpPost]
    public async Task<IActionResult> Delete(int id, EmployeeListQuery query, CancellationToken ct)
    {
        var result = await _employees.DeleteAsync(id, ct);

        if (result.Succeeded)
            TempData["Success"] = $"Employee '{result.Value}' was deleted.";
        else if (result.IsNotFound)
            TempData["Warning"] = "That employee no longer exists.";
        else
            TempData["Error"] = result.Errors.FirstOrDefault()?.Message ?? "The employee could not be deleted.";

        // Return to the same filtered / paged list the user came from.
        return RedirectToAction(nameof(Index),
            new { search = query.Search, departmentId = query.DepartmentId, page = query.Page, pageSize = query.PageSize });
    }

    // ---------------------------------------------------------------- photo

    /// <summary>Streams a stored photo. Photos live outside wwwroot, so this is the only way to reach them.</summary>
    [HttpGet]
    public async Task<IActionResult> Photo(int id, CancellationToken ct)
    {
        var photo = await _employees.GetPhotoAsync(id, ct);
        if (photo is null)
            return NotFound();

        Response.Headers.CacheControl = "private, max-age=86400";   // URL carries ?v=<file name>, so replacements bust the cache
        return File(photo.Content, photo.ContentType);
    }

    private void AddErrors(IEnumerable<ServiceError> errors)
    {
        foreach (var error in errors)
            ModelState.AddModelError(error.Field, error.Message);
    }
}
