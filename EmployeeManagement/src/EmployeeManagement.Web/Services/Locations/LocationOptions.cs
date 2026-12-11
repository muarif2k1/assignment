namespace EmployeeManagement.Web.Services.Locations;

public class LocationOptions
{
    public const string SectionName = "Location";

    /// <summary>When a pincode is not in the master tables, try the public India Post lookup and cache the result.</summary>
    public bool UseExternalLookup { get; set; } = true;

    public string ExternalLookupBaseUrl { get; set; } = "https://api.postalpincode.in/";
    public int ExternalLookupTimeoutSeconds { get; set; } = 5;
}
