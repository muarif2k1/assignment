namespace EmployeeManagement.Web.Services.Locations;

public interface IExternalPincodeClient
{
    /// <returns>Matching localities; an empty list when the pincode is unknown. Throws when the service is unreachable.</returns>
    Task<IReadOnlyList<ExternalLocation>> LookupAsync(string pincode, CancellationToken cancellationToken);
}
