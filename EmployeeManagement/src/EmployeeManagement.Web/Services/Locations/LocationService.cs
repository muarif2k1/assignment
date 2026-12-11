using EmployeeManagement.Web.Data;
using EmployeeManagement.Web.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EmployeeManagement.Web.Services.Locations;

/// <summary>
/// Pincode -> cities -> state -> country resolution.
/// 1) Master tables are the source of truth. 2) If the pincode is unknown and external lookup is
/// enabled, the public API is queried and the result is cached into the master tables.
/// </summary>
public sealed class LocationService : ILocationService
{
    private readonly AppDbContext _db;
    private readonly IExternalPincodeClient _external;
    private readonly LocationOptions _options;
    private readonly ILogger<LocationService> _logger;

    public LocationService(AppDbContext db, IExternalPincodeClient external, IOptions<LocationOptions> options,
        ILogger<LocationService> logger)
    {
        _db = db;
        _external = external;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<PincodeLookupResult> LookupAsync(string? pincode, CancellationToken cancellationToken = default)
    {
        if (!PincodeFormat.IsValid(pincode))
        {
            return new PincodeLookupResult
            {
                Status = PincodeLookupStatus.Invalid,
                Message = "Enter a valid 6-digit pincode."
            };
        }

        var pin = pincode!.Trim();

        try
        {
            var locations = await QueryMasterAsync(pin, cancellationToken);
            if (locations.Count > 0)
                return Found(locations);

            if (!_options.UseExternalLookup)
                return NotFound(pin);

            IReadOnlyList<ExternalLocation> external;
            try
            {
                external = await _external.LookupAsync(pin, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "External pincode lookup failed for {Pincode}", pin);
                return new PincodeLookupResult
                {
                    Status = PincodeLookupStatus.ServiceError,
                    Message = "The location service is currently unavailable. Please try again later."
                };
            }

            if (external.Count == 0)
                return NotFound(pin);

            await CacheAsync(pin, external, cancellationToken);

            locations = await QueryMasterAsync(pin, cancellationToken);
            return locations.Count > 0 ? Found(locations) : NotFound(pin);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Pincode lookup failed for {Pincode}", pin);
            return new PincodeLookupResult
            {
                Status = PincodeLookupStatus.ServiceError,
                Message = "Something went wrong while looking up the pincode. Please try again."
            };
        }
    }

    private async Task<List<LocationOption>> QueryMasterAsync(string pincode, CancellationToken ct) =>
        await _db.Locations.AsNoTracking()
            .Where(l => l.Pincode == pincode)
            .OrderBy(l => l.City)
            .Select(l => new LocationOption
            {
                Id = l.Id,
                City = l.City,
                State = l.State.Name,
                Country = l.State.Country.Name
            })
            .ToListAsync(ct);

    private async Task CacheAsync(string pincode, IReadOnlyList<ExternalLocation> items, CancellationToken ct)
    {
        try
        {
            foreach (var item in items.DistinctBy(i => (i.City, i.State, i.Country)))
            {
                var country = await GetOrAddCountryAsync(Clip(item.Country, 100), ct);
                var state = await GetOrAddStateAsync(Clip(item.State, 100), country.Id, ct);
                var city = Clip(item.City, 150);

                var exists = await _db.Locations.AnyAsync(l => l.Pincode == pincode && l.City == city, ct);
                if (!exists)
                {
                    _db.Locations.Add(new Location { Pincode = pincode, City = city, StateId = state.Id });
                    await _db.SaveChangesAsync(ct);
                }
            }
        }
        catch (DbUpdateException ex)
        {
            // Another request cached the same rows first (unique index) - that is fine, we simply re-read.
            _logger.LogInformation(ex, "Location cache insert raced for pincode {Pincode}", pincode);
            _db.ChangeTracker.Clear();
        }
    }

    private async Task<Country> GetOrAddCountryAsync(string name, CancellationToken ct)
    {
        var country = await _db.Countries.FirstOrDefaultAsync(c => c.Name == name, ct);
        if (country is not null)
            return country;

        country = new Country { Name = name };
        _db.Countries.Add(country);
        await _db.SaveChangesAsync(ct);
        return country;
    }

    private async Task<State> GetOrAddStateAsync(string name, int countryId, CancellationToken ct)
    {
        var state = await _db.States.FirstOrDefaultAsync(s => s.CountryId == countryId && s.Name == name, ct);
        if (state is not null)
            return state;

        state = new State { Name = name, CountryId = countryId };
        _db.States.Add(state);
        await _db.SaveChangesAsync(ct);
        return state;
    }

    private static string Clip(string value, int max) => value.Length <= max ? value : value[..max];

    private static PincodeLookupResult Found(IReadOnlyList<LocationOption> locations) =>
        new() { Status = PincodeLookupStatus.Found, Locations = locations };

    private static PincodeLookupResult NotFound(string pincode) =>
        new()
        {
            Status = PincodeLookupStatus.NotFound,
            Message = $"No location information was found for pincode {pincode}."
        };
}
