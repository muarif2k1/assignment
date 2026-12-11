using System.Text.Json;

namespace EmployeeManagement.Web.Services.Locations;

/// <summary>Client for the free India Post pincode API (https://api.postalpincode.in).</summary>
public sealed class IndiaPostPincodeClient : IExternalPincodeClient
{
    private readonly HttpClient _httpClient;

    public IndiaPostPincodeClient(HttpClient httpClient) => _httpClient = httpClient;

    public async Task<IReadOnlyList<ExternalLocation>> LookupAsync(string pincode, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync($"pincode/{Uri.EscapeDataString(pincode)}", cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Array || root.GetArrayLength() == 0)
            return Array.Empty<ExternalLocation>();

        var first = root[0];
        if (!first.TryGetProperty("PostOffice", out var offices) || offices.ValueKind != JsonValueKind.Array)
            return Array.Empty<ExternalLocation>();   // "No records found" comes back with PostOffice = null

        var result = new List<ExternalLocation>();
        foreach (var office in offices.EnumerateArray())
        {
            var name = Read(office, "Name");
            var state = Read(office, "State");
            var country = Read(office, "Country");
            if (name is null || state is null)
                continue;

            result.Add(new ExternalLocation(name, state, country ?? "India"));
        }

        return result;
    }

    private static string? Read(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()?.Trim()
            : null;
}
