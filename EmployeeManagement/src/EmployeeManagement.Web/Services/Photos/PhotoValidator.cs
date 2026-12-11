namespace EmployeeManagement.Web.Services.Photos;

/// <summary>
/// Server-side photo validation. Never trusts the client: extension, declared content type, size
/// AND the real file signature (magic bytes) must all agree.
/// </summary>
public static class PhotoValidator
{
    private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    public const string InvalidTypeMessage = "Only JPG, JPEG and PNG images are allowed.";

    /// <returns>An error message, or null when the file is acceptable.</returns>
    public static string? Validate(string? fileName, string? contentType, long length, Stream content, PhotoOptions options)
    {
        if (length <= 0)
            return "The selected photo is empty.";

        if (length > options.MaxBytes)
            return $"The photo must be {options.MaxBytes / (1024 * 1024)} MB or smaller.";

        var extension = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        if (!options.AllowedExtensions.Contains(extension))
            return InvalidTypeMessage;

        if (string.IsNullOrWhiteSpace(contentType) ||
            !options.AllowedContentTypes.Contains(contentType.Trim().ToLowerInvariant()))
            return InvalidTypeMessage;

        var header = new byte[PngSignature.Length];
        var read = content.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);

        var isPng = read >= PngSignature.Length && header.AsSpan(0, PngSignature.Length).SequenceEqual(PngSignature);
        var isJpeg = read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;

        var matches = extension == ".png" ? isPng : isJpeg;
        if (!matches)
            return "The file content is not a valid image of the selected type.";

        if (content.CanSeek)
            content.Position = 0;

        return null;
    }

    /// <summary>Canonical extension used for the stored file (".jpeg" is stored as ".jpg").</summary>
    public static string StoredExtension(string? fileName) =>
        string.Equals(Path.GetExtension(fileName ?? string.Empty), ".png", StringComparison.OrdinalIgnoreCase) ? ".png" : ".jpg";
}
