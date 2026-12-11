namespace EmployeeManagement.Web.Domain.Entities;

public class Country
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public ICollection<State> States { get; set; } = new List<State>();
}
