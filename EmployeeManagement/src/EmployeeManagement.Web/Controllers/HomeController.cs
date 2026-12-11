using System.Diagnostics;
using EmployeeManagement.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Web.Controllers;

public class HomeController : Controller
{
    [HttpGet]
    public IActionResult Index() => RedirectToAction("Index", "Employees");

    [HttpGet]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View("Error", new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });

    /// <summary>Friendly pages for 404 / 403 / etc. (wired with UseStatusCodePagesWithReExecute).</summary>
    [HttpGet]
    public IActionResult HttpStatus(int code)
    {
        var model = code switch
        {
            404 => new ErrorViewModel { StatusCode = 404, Title = "Page not found", Message = "The page or record you asked for does not exist." },
            400 => new ErrorViewModel { StatusCode = 400, Title = "Bad request", Message = "The request could not be understood." },
            413 => new ErrorViewModel { StatusCode = 413, Title = "Upload too large", Message = "The submitted data was too large." },
            _ => new ErrorViewModel { StatusCode = code, Title = "Something went wrong", Message = "The request could not be completed." }
        };

        Response.StatusCode = code;
        return View("Error", model);
    }
}
