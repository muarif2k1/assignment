using EmployeeManagement.Web.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Web.Data;

/// <summary>Sample master data (generated from the same source as Database/EmployeeManagementDb.sql).</summary>
public static class SeedData
{
    public static void Apply(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Department>().HasData(
            new Department { Id = 1, Name = "Engineering" },
            new Department { Id = 2, Name = "Human Resources" },
            new Department { Id = 3, Name = "Finance" },
            new Department { Id = 4, Name = "Sales" },
            new Department { Id = 5, Name = "Marketing" },
            new Department { Id = 6, Name = "Operations" },
            new Department { Id = 7, Name = "IT Support" },
            new Department { Id = 8, Name = "Legal" });

        modelBuilder.Entity<Country>().HasData(new Country { Id = 1, Name = "India" });

        modelBuilder.Entity<State>().HasData(
            new State { Id = 1, Name = "Maharashtra", CountryId = 1 },
            new State { Id = 2, Name = "Karnataka", CountryId = 1 },
            new State { Id = 3, Name = "Delhi", CountryId = 1 },
            new State { Id = 4, Name = "Tamil Nadu", CountryId = 1 },
            new State { Id = 5, Name = "Gujarat", CountryId = 1 },
            new State { Id = 6, Name = "Telangana", CountryId = 1 },
            new State { Id = 7, Name = "West Bengal", CountryId = 1 });

        modelBuilder.Entity<Location>().HasData(
            new Location { Id = 1, Pincode = "400001", City = "Fort", StateId = 1 },
            new Location { Id = 2, Pincode = "400001", City = "Mumbai G.P.O.", StateId = 1 },
            new Location { Id = 3, Pincode = "400001", City = "Horniman Circle", StateId = 1 },
            new Location { Id = 4, Pincode = "400050", City = "Bandra West", StateId = 1 },
            new Location { Id = 5, Pincode = "400050", City = "Pali Hill", StateId = 1 },
            new Location { Id = 6, Pincode = "400051", City = "Bandra East", StateId = 1 },
            new Location { Id = 7, Pincode = "400070", City = "Kurla West", StateId = 1 },
            new Location { Id = 8, Pincode = "411001", City = "Pune G.P.O.", StateId = 1 },
            new Location { Id = 9, Pincode = "411001", City = "Pune Camp", StateId = 1 },
            new Location { Id = 10, Pincode = "411014", City = "Viman Nagar", StateId = 1 },
            new Location { Id = 11, Pincode = "411014", City = "Kharadi", StateId = 1 },
            new Location { Id = 12, Pincode = "560001", City = "Bangalore G.P.O.", StateId = 2 },
            new Location { Id = 13, Pincode = "560001", City = "Raj Bhavan", StateId = 2 },
            new Location { Id = 14, Pincode = "560001", City = "Vidhana Soudha", StateId = 2 },
            new Location { Id = 15, Pincode = "560034", City = "Koramangala", StateId = 2 },
            new Location { Id = 16, Pincode = "560034", City = "Ejipura", StateId = 2 },
            new Location { Id = 17, Pincode = "560103", City = "Bellandur", StateId = 2 },
            new Location { Id = 18, Pincode = "110001", City = "Connaught Place", StateId = 3 },
            new Location { Id = 19, Pincode = "110001", City = "Parliament Street", StateId = 3 },
            new Location { Id = 20, Pincode = "110016", City = "Hauz Khas", StateId = 3 },
            new Location { Id = 21, Pincode = "110016", City = "IIT Delhi", StateId = 3 },
            new Location { Id = 22, Pincode = "600001", City = "Chennai G.P.O.", StateId = 4 },
            new Location { Id = 23, Pincode = "600001", City = "Flower Bazaar", StateId = 4 },
            new Location { Id = 24, Pincode = "600020", City = "Adyar", StateId = 4 },
            new Location { Id = 25, Pincode = "600020", City = "Indira Nagar", StateId = 4 },
            new Location { Id = 26, Pincode = "380001", City = "Ahmedabad G.P.O.", StateId = 5 },
            new Location { Id = 27, Pincode = "380001", City = "Khanpur", StateId = 5 },
            new Location { Id = 28, Pincode = "500001", City = "Hyderabad G.P.O.", StateId = 6 },
            new Location { Id = 29, Pincode = "500001", City = "Abids", StateId = 6 },
            new Location { Id = 30, Pincode = "500081", City = "Madhapur", StateId = 6 },
            new Location { Id = 31, Pincode = "500081", City = "HITEC City", StateId = 6 },
            new Location { Id = 32, Pincode = "700001", City = "Kolkata G.P.O.", StateId = 7 },
            new Location { Id = 33, Pincode = "700001", City = "Dalhousie", StateId = 7 });
    }
}
