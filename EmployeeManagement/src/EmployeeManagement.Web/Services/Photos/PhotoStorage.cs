using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace EmployeeManagement.Web.Services.Photos;

/// <summary>
/// Stores photos on disk OUTSIDE wwwroot with random server-generated names. Files are only
/// reachable through EmployeesController.Photo, never as static files, so uploaded content can
/// never be executed or enumerated by URL.
/// </summary>
public sealed partial class PhotoStorage : IPhotoStorage
{
    // Only names this class generates are ever accepted -> no path traversal possible.
    [GeneratedRegex(@"^[0-9a-f]{32}\.(jpg|png)$")]
    private static partial Regex StoredNameRegex();

    private readonly PhotoOptions _options;
    private readonly string _root;
    private readonly ILogger<PhotoStorage> _logger;

    public PhotoStorage(IOptions<PhotoOptions> options, IWebHostEnvironment environment, ILogger<PhotoStorage> logger)
    {
        _options = options.Value;
        _logger = logger;

        var folder = _options.StorageFolder;
        _root = Path.GetFullPath(Path.IsPathRooted(folder) ? folder : Path.Combine(environment.ContentRootPath, folder));
        Directory.CreateDirectory(_root);
    }

    public string? Validate(IFormFile file)
    {
        using var stream = file.OpenReadStream();
        return PhotoValidator.Validate(file.FileName, file.ContentType, file.Length, stream, _options);
    }

    public async Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        var fileName = $"{Guid.NewGuid():N}{PhotoValidator.StoredExtension(file.FileName)}";
        var path = Path.Combine(_root, fileName);

        await using var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None,
            bufferSize: 81920, useAsync: true);
        await file.CopyToAsync(target, cancellationToken);
        return fileName;
    }

    public void Delete(string? fileName)
    {
        if (string.IsNullOrEmpty(fileName) || !StoredNameRegex().IsMatch(fileName))
            return;

        try
        {
            var path = Path.Combine(_root, fileName);
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception ex)
        {
            // A leftover orphan file is harmless; never fail the business operation because of it.
            _logger.LogWarning(ex, "Could not delete photo file {FileName}", fileName);
        }
    }

    public Stream? Open(string fileName)
    {
        if (!StoredNameRegex().IsMatch(fileName))
            return null;

        var path = Path.Combine(_root, fileName);
        if (!File.Exists(path))
            return null;

        return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
    }

    public string GetContentType(string fileName) =>
        fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg";
}
