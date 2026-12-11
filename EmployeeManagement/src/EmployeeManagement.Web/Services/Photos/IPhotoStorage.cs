namespace EmployeeManagement.Web.Services.Photos;

public interface IPhotoStorage
{
    /// <returns>An error message, or null when the file is valid.</returns>
    string? Validate(IFormFile file);

    /// <returns>The generated file name that must be stored in the database.</returns>
    Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken = default);

    void Delete(string? fileName);

    /// <returns>A read stream, or null when the file does not exist / the name is not a valid stored name.</returns>
    Stream? Open(string fileName);

    string GetContentType(string fileName);
}
