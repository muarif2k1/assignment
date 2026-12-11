using EmployeeManagement.Web.Services.Locations;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Web.Controllers;

public class LocationController : Controller
{
    private readonly ILocationService _locations;

    public LocationController(ILocationService locations) => _locations = locations;

    /// <summary>JSON endpoint used by the registration form: pincode -> cities (+ state, country).</summary>
    [HttpGet]
    public async Task<IActionResult> Lookup(string? pincode, CancellationToken ct)
    {
        var result = await _locations.LookupAsync(pincode, ct);

        return Json(new
        {
            status = result.Status.ToString().ToLowerInvariant(),   // found | invalid | notfound | serviceerror
            message = result.Message,
            locations = result.Locations.Select(l => new { id = l.Id, city = l.City, state = l.State, country = l.Country })
        });
    }
}
