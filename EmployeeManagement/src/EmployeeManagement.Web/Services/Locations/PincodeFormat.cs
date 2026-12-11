using System.Text.RegularExpressions;

namespace EmployeeManagement.Web.Services.Locations;

public static partial class PincodeFormat
{
    [GeneratedRegex(@"^[1-9][0-9]{5}$")]
    private static partial Regex PincodeRegex();

    /// <summary>Indian PIN code: 6 digits, first digit 1-9.</summary>
    public static bool IsValid(string? pincode) => pincode is not null && PincodeRegex().IsMatch(pincode.Trim());
}
