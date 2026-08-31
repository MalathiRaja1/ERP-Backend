namespace ERP.Api.Entities;

public enum AuditAction
{
    Created,
    Updated,
    Deleted
}

// One row per changed entity per SaveChanges call. Captured automatically by
// ApplicationDbContext.SaveChangesAsync — no controller needs to log this manually.
public class AuditLog
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string? UserId { get; set; }
    public string? UserName { get; set; }
    public AuditAction Action { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    // Human-readable summary of what changed, e.g. "UnitPrice: 25000 -> 27000, ReorderLevel: 5 -> 10"
    public string? Summary { get; set; }
}
