namespace EmployeeManagement.Web.Notifications;

public class NotificationOptions
{
    /// <summary>Delivery attempts per channel before the notification is marked Failed.</summary>
    public int MaxAttempts { get; set; } = 3;

    public int RetryDelayMilliseconds { get; set; } = 300;
}

public class EmailOptions
{
    /// <summary>
    /// true  = write each mail as an .eml file into PickupDirectory (works with zero setup, great for demos).
    /// false = send through the SMTP server configured below.
    /// </summary>
    public bool UsePickupDirectory { get; set; } = true;

    public string PickupDirectory { get; set; } = "App_Data/emails";

    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 10;

    public string FromAddress { get; set; } = "no-reply@employeemanagement.local";
    public string FromName { get; set; } = "Employee Management";
}
