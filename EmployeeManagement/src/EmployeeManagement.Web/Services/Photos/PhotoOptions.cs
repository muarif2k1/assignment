namespace EmployeeManagement.Web.Services.Photos;

public class PhotoOptions
{
    public const string SectionName = "Photos";

    /// <summary>Relative paths are resolved against the content root. Kept OUTSIDE wwwroot on purpose.</summary>
    public string StorageFolder { get; set; } = "App_Data/photos";

    public long MaxBytes { get; set; } = 2 * 1024 * 1024;

    public string[] AllowedExtensions { get; } = new[] { ".jpg", ".jpeg", ".png" };
    public string[] AllowedContentTypes { get; } = new[] { "image/jpeg", "image/png" };
}
