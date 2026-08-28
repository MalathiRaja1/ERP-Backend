using Microsoft.AspNetCore.Identity;

namespace ERP.Api.Entities;

// Roles seeded at startup: Admin, InventoryManager, SalesExecutive, Accountant, HRManager, Employee
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
