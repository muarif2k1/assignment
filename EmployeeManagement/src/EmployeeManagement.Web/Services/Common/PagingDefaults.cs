namespace EmployeeManagement.Web.Services.Common;

public static class PagingDefaults
{
    public static readonly int[] AllowedPageSizes = { 10, 20, 50 };

    /// <summary>Falls back to the first allowed size when the requested one is not allowed (prevents huge page sizes).</summary>
    public static int NormalizePageSize(int requested) =>
        AllowedPageSizes.Contains(requested) ? requested : AllowedPageSizes[0];
}
