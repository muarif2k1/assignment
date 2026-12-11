namespace EmployeeManagement.Web.ViewModels;

public sealed class ErrorViewModel
{
    public string? RequestId { get; init; }
    public int StatusCode { get; init; } = 500;
    public string Title { get; init; } = "Something went wrong";
    public string Message { get; init; } = "An unexpected error occurred. Please try again.";
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
