namespace EmployeeManagement.Web.Domain.Entities;

/// <summary>
/// Location master row: one pincode can map to many cities/localities (post offices).
/// Resolving a Location row resolves City -> State -> Country.
/// </summary>
public class Location
{
    public int Id { get; set; }
    public string Pincode { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;

    public int StateId { get; set; }
    public State State { get; set; } = null!;

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
