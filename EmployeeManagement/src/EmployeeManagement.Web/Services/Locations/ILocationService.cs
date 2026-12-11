namespace EmployeeManagement.Web.Services.Locations;

public interface ILocationService
{
    Task<PincodeLookupResult> LookupAsync(string? pincode, CancellationToken cancellationToken = default);
}
