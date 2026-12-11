namespace EmployeeManagement.Web.Services.Common;

/// <param name="Field">Model property name the error belongs to; empty for a general (summary) error.</param>
public sealed record ServiceError(string Field, string Message);

/// <summary>Outcome of a service operation; lets services report validation problems without exceptions.</summary>
public sealed class ServiceResult<T>
{
    private ServiceResult()
    {
    }

    public bool Succeeded { get; private init; }
    public bool IsNotFound { get; private init; }
    public T? Value { get; private init; }
    public IReadOnlyList<ServiceError> Errors { get; private init; } = Array.Empty<ServiceError>();

    public static ServiceResult<T> Success(T value) => new() { Succeeded = true, Value = value };

    public static ServiceResult<T> Failure(IEnumerable<ServiceError> errors) => new() { Errors = errors.ToList() };

    public static ServiceResult<T> Failure(string field, string message) =>
        new() { Errors = new[] { new ServiceError(field, message) } };

    public static ServiceResult<T> NotFound() => new() { IsNotFound = true };
}
