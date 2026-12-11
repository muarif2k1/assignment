using EmployeeManagement.Web.Services.Photos;

namespace EmployeeManagement.Tests;

public class PhotoValidatorTests
{
    private static readonly PhotoOptions Options = new();

    private static readonly byte[] JpegHeader = { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46 };
    private static readonly byte[] PngHeader = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0 };

    private static string? Validate(string name, string contentType, byte[] bytes, long? length = null)
    {
        using var stream = new MemoryStream(bytes);
        return PhotoValidator.Validate(name, contentType, length ?? bytes.Length, stream, Options);
    }

    [Theory]
    [InlineData("me.jpg", "image/jpeg")]
    [InlineData("me.JPEG", "image/jpeg")]
    public void Accepts_valid_jpeg(string name, string type) =>
        Assert.Null(Validate(name, type, JpegHeader));

    [Fact]
    public void Accepts_valid_png() =>
        Assert.Null(Validate("me.png", "image/png", PngHeader));

    [Fact]
    public void Rejects_disallowed_extension() =>
        Assert.NotNull(Validate("me.gif", "image/gif", JpegHeader));

    [Fact]
    public void Rejects_disallowed_content_type() =>
        Assert.NotNull(Validate("me.jpg", "text/html", JpegHeader));

    [Fact]
    public void Rejects_file_larger_than_2MB() =>
        Assert.NotNull(Validate("me.jpg", "image/jpeg", JpegHeader, length: 2 * 1024 * 1024 + 1));

    [Fact]
    public void Accepts_file_of_exactly_2MB() =>
        Assert.Null(Validate("me.jpg", "image/jpeg", JpegHeader, length: 2 * 1024 * 1024));

    [Fact]
    public void Rejects_empty_file() =>
        Assert.NotNull(Validate("me.jpg", "image/jpeg", Array.Empty<byte>()));

    [Fact]
    public void Rejects_script_renamed_to_jpg() =>
        Assert.NotNull(Validate("evil.jpg", "image/jpeg", System.Text.Encoding.ASCII.GetBytes("<script>alert(1)</script>")));

    [Fact]
    public void Rejects_png_content_with_jpg_extension() =>
        Assert.NotNull(Validate("me.jpg", "image/jpeg", PngHeader));

    [Fact]
    public void Stored_extension_is_normalised() =>
        Assert.Equal(".jpg", PhotoValidator.StoredExtension("photo.JPEG"));
}
