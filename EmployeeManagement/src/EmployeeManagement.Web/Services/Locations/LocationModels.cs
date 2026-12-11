namespace EmployeeManagement.Web.Services.Locations;

public sealed class LocationOption
{
    public int Id { get; init; }
    public string City { get; init; } = string.Empty;
    public string State { get; init; } = string.Empty;
    public string Country { get; init; } = string.Empty;
}

public enum PincodeLookupStatus
{
    Found,
    Invalid,
    NotFound,
    ServiceError
}

public sealed class PincodeLookupResult
{
    public PincodeLookupStatus Status { get; init; }
    public string? Message { get; init; }
    public IReadOnlyList<LocationOption> Locations { get; init; } = Array.Empty<LocationOption>();
}

public sealed record ExternalLocation(string City, string State, string Country);
