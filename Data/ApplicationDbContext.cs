using ERP.Api.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace ERP.Api.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    private readonly IHttpContextAccessor? _httpContextAccessor;

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, IHttpContextAccessor? httpContextAccessor = null)
        : base(options)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    // Inventory
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<StockItem> StockItems => Set<StockItem>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    // Sales
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Quotation> Quotations => Set<Quotation>();
    public DbSet<QuotationItem> QuotationItems => Set<QuotationItem>();
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<SalesOrderItem> SalesOrderItems => Set<SalesOrderItem>();
    public DbSet<Invoice> Invoices => Set<Invoice>();

    // Finance
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
    public DbSet<Payment> Payments => Set<Payment>();

    // HR
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<PayrollRun> PayrollRuns => Set<PayrollRun>();
    public DbSet<Attendance> Attendances => Set<Attendance>();

    // Audit
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<ProjectMilestone> ProjectMilestones => Set<ProjectMilestone>();
    public DbSet<ProjectTask> ProjectTasks => Set<ProjectTask>();

    public DbSet<CompanySettings> CompanySettings => Set<CompanySettings>();
    public DbSet<DocumentSequence> DocumentSequences => Set<DocumentSequence>();

    public DbSet<EwayBill> EwayBills => Set<EwayBill>();

    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<LeadActivity> LeadActivities => Set<LeadActivity>();

    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
    public DbSet<SupplierBill> SupplierBills => Set<SupplierBill>();
    public DbSet<SupplierPayment> SupplierPayments => Set<SupplierPayment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // --- Decimal precision ---
        builder.Entity<Product>().Property(p => p.UnitPrice).HasPrecision(18, 2);
        builder.Entity<Customer>().Property(c => c.CreditLimit).HasPrecision(18, 2);
        builder.Entity<Quotation>().Property(q => q.TotalAmount).HasPrecision(18, 2);
        builder.Entity<QuotationItem>().Property(q => q.UnitPrice).HasPrecision(18, 2);
        builder.Entity<SalesOrder>().Property(s => s.TotalAmount).HasPrecision(18, 2);
        builder.Entity<SalesOrderItem>().Property(s => s.UnitPrice).HasPrecision(18, 2);
        builder.Entity<Invoice>().Property(i => i.TotalAmount).HasPrecision(18, 2);
        builder.Entity<Payment>().Property(p => p.Amount).HasPrecision(18, 2);
        builder.Entity<LedgerEntry>().Property(l => l.Debit).HasPrecision(18, 2);
        builder.Entity<LedgerEntry>().Property(l => l.Credit).HasPrecision(18, 2);
        builder.Entity<Employee>().Property(e => e.Salary).HasPrecision(18, 2);
        builder.Entity<PayrollRun>().Property(p => p.GrossPay).HasPrecision(18, 2);
        builder.Entity<PayrollRun>().Property(p => p.Deductions).HasPrecision(18, 2);
        builder.Entity<PayrollRun>().Property(p => p.NetPay).HasPrecision(18, 2);
        builder.Entity<Project>().Property(p => p.Budget).HasPrecision(18, 2);

        builder.Entity<Product>().Property(p => p.TaxRatePercent).HasPrecision(5, 2);
        builder.Entity<QuotationItem>().Property(i => i.TaxRatePercent).HasPrecision(5, 2);
        builder.Entity<SalesOrderItem>().Property(i => i.TaxRatePercent).HasPrecision(5, 2);
        builder.Entity<Quotation>().Property(q => q.Subtotal).HasPrecision(18, 2);
        builder.Entity<Quotation>().Property(q => q.CgstAmount).HasPrecision(18, 2);
        builder.Entity<Quotation>().Property(q => q.SgstAmount).HasPrecision(18, 2);
        builder.Entity<Quotation>().Property(q => q.IgstAmount).HasPrecision(18, 2);
        builder.Entity<SalesOrder>().Property(o => o.Subtotal).HasPrecision(18, 2);
        builder.Entity<SalesOrder>().Property(o => o.CgstAmount).HasPrecision(18, 2);
        builder.Entity<SalesOrder>().Property(o => o.SgstAmount).HasPrecision(18, 2);
        builder.Entity<SalesOrder>().Property(o => o.IgstAmount).HasPrecision(18, 2);
        builder.Entity<Invoice>().Property(i => i.Subtotal).HasPrecision(18, 2);
        builder.Entity<Invoice>().Property(i => i.CgstAmount).HasPrecision(18, 2);
        builder.Entity<Invoice>().Property(i => i.SgstAmount).HasPrecision(18, 2);
        builder.Entity<Invoice>().Property(i => i.IgstAmount).HasPrecision(18, 2);
        builder.Entity<Customer>().Property(c => c.CreditLimit).HasPrecision(18, 2);

        builder.Entity<Campaign>().Property(c => c.Budget).HasPrecision(18, 2);
        builder.Entity<Campaign>().Property(c => c.ActualSpend).HasPrecision(18, 2);
        builder.Entity<Lead>().Property(l => l.EstimatedValue).HasPrecision(18, 2);

        builder.Entity<PurchaseOrderItem>().Property(i => i.TaxRatePercent).HasPrecision(5, 2);
        builder.Entity<PurchaseOrder>().Property(o => o.Subtotal).HasPrecision(18, 2);
        builder.Entity<PurchaseOrder>().Property(o => o.CgstAmount).HasPrecision(18, 2);
        builder.Entity<PurchaseOrder>().Property(o => o.SgstAmount).HasPrecision(18, 2);
        builder.Entity<PurchaseOrder>().Property(o => o.IgstAmount).HasPrecision(18, 2);
        builder.Entity<PurchaseOrder>().Property(o => o.TotalAmount).HasPrecision(18, 2);
        builder.Entity<SupplierBill>().Property(b => b.Subtotal).HasPrecision(18, 2);
        builder.Entity<SupplierBill>().Property(b => b.CgstAmount).HasPrecision(18, 2);
        builder.Entity<SupplierBill>().Property(b => b.SgstAmount).HasPrecision(18, 2);
        builder.Entity<SupplierBill>().Property(b => b.IgstAmount).HasPrecision(18, 2);
        builder.Entity<SupplierBill>().Property(b => b.TotalAmount).HasPrecision(18, 2);
        builder.Entity<SupplierPayment>().Property(p => p.Amount).HasPrecision(18, 2);

        builder.Entity<DocumentSequence>().HasIndex(s => new { s.DocumentType, s.FinancialYear }).IsUnique();


        // --- FK / delete behavior ---
        builder.Entity<Product>()
            .HasOne(p => p.Category).WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Product>()
            .HasOne(p => p.Supplier).WithMany(s => s.Products)
            .HasForeignKey(p => p.SupplierId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<StockItem>()
            .HasOne(s => s.Product).WithMany(p => p.StockItems)
            .HasForeignKey(s => s.ProductId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<StockItem>()
            .HasOne(s => s.Warehouse).WithMany(w => w.StockItems)
            .HasForeignKey(s => s.WarehouseId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<QuotationItem>()
            .HasOne(i => i.Quotation).WithMany(q => q.Items)
            .HasForeignKey(i => i.QuotationId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<QuotationItem>()
            .HasOne(i => i.Product)
            .WithMany().HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Quotation>()
            .HasOne(q => q.Customer).WithMany()
            .HasForeignKey(q => q.CustomerId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Quotation>()
            .HasOne(q => q.ConvertedSalesOrder).WithOne()
            .HasForeignKey<Quotation>(q => q.ConvertedSalesOrderId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Attendance>()
            .HasOne(a => a.Employee).WithMany(e => e.AttendanceRecords)
            .HasForeignKey(a => a.EmployeeId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Attendance>()
            .HasIndex(a => new { a.EmployeeId, a.Date }).IsUnique();

        builder.Entity<SalesOrderItem>()
            .HasOne(i => i.SalesOrder).WithMany(o => o.Items)
            .HasForeignKey(i => i.SalesOrderId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<SalesOrderItem>()
            .HasOne(i => i.Product)
            .WithMany().HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Invoice>()
            .HasOne(i => i.SalesOrder).WithOne(o => o.Invoice)
            .HasForeignKey<Invoice>(i => i.SalesOrderId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Payment>()
            .HasOne(p => p.Invoice).WithMany(i => i.Payments)
            .HasForeignKey(p => p.InvoiceId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Employee>()
            .HasOne(e => e.Department).WithMany(d => d.Employees)
            .HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Employee>()
            .HasIndex(e => e.UserId).IsUnique();

        builder.Entity<Project>()
            .HasOne(p => p.Customer).WithMany()
            .HasForeignKey(p => p.CustomerId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Project>()
            .HasOne(p => p.ManagerEmployee).WithMany()
            .HasForeignKey(p => p.ManagerEmployeeId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ProjectMember>()
            .HasOne(m => m.Project).WithMany(p => p.Members)
            .HasForeignKey(m => m.ProjectId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ProjectMember>()
            .HasOne(m => m.Employee).WithMany()
            .HasForeignKey(m => m.EmployeeId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ProjectMilestone>()
            .HasOne(m => m.Project).WithMany(p => p.Milestones)
            .HasForeignKey(m => m.ProjectId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ProjectTask>()
            .HasOne(t => t.Project).WithMany(p => p.Tasks)
            .HasForeignKey(t => t.ProjectId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ProjectTask>()
            .HasOne(t => t.Milestone).WithMany(m => m.Tasks)
            .HasForeignKey(t => t.MilestoneId).OnDelete(DeleteBehavior.SetNull);

        builder.Entity<ProjectTask>()
            .HasOne(t => t.AssignedToEmployee).WithMany()
            .HasForeignKey(t => t.AssignedToEmployeeId).OnDelete(DeleteBehavior.SetNull);

        builder.Entity<SalesOrder>()
            .HasOne(o => o.Project).WithMany()
            .HasForeignKey(o => o.ProjectId).OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Lead>()
           .HasOne(l => l.Campaign).WithMany(c => c.Leads)
           .HasForeignKey(l => l.CampaignId).OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Lead>()
            .HasOne(l => l.AssignedToEmployee).WithMany()
            .HasForeignKey(l => l.AssignedToEmployeeId).OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Lead>()
            .HasOne(l => l.ConvertedCustomer).WithMany()
            .HasForeignKey(l => l.ConvertedCustomerId).OnDelete(DeleteBehavior.SetNull);

        builder.Entity<LeadActivity>()
            .HasOne(a => a.Lead).WithMany(l => l.Activities)
            .HasForeignKey(a => a.LeadId).OnDelete(DeleteBehavior.Cascade);


        builder.Entity<Project>().HasIndex(p => p.Code).IsUnique();

        builder.Entity<EwayBill>()
       .HasOne(e => e.Invoice).WithMany()
       .HasForeignKey(e => e.InvoiceId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<PurchaseOrder>()
          .HasOne(po => po.Supplier).WithMany()
          .HasForeignKey(po => po.SupplierId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PurchaseOrderItem>()
            .HasOne(i => i.PurchaseOrder).WithMany(po => po.Items)
            .HasForeignKey(i => i.PurchaseOrderId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<PurchaseOrderItem>()
            .HasOne(i => i.Product).WithMany()
            .HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<SupplierBill>()
            .HasOne(b => b.PurchaseOrder).WithOne(po => po.Bill)
            .HasForeignKey<SupplierBill>(b => b.PurchaseOrderId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<SupplierPayment>()
            .HasOne(p => p.SupplierBill).WithMany(b => b.Payments)
            .HasForeignKey(p => p.SupplierBillId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PurchaseOrder>().HasIndex(po => po.PoNumber).IsUnique();
        builder.Entity<SupplierBill>().HasIndex(b => b.BillNumber).IsUnique();



        builder.Entity<EwayBill>().HasIndex(e => e.InvoiceId).IsUnique();

        // Unique business keys
        builder.Entity<Product>().HasIndex(p => p.Sku).IsUnique();
        builder.Entity<Quotation>().HasIndex(q => q.QuotationNumber).IsUnique();
        builder.Entity<SalesOrder>().HasIndex(s => s.OrderNumber).IsUnique();
        builder.Entity<Invoice>().HasIndex(i => i.InvoiceNumber).IsUnique();
        builder.Entity<Account>().HasIndex(a => a.Code).IsUnique();
        builder.Entity<Employee>().HasIndex(e => e.EmployeeCode).IsUnique();

        // --- Postgres UTC DateTime converter, applied to every DateTime/DateTime? property ---
        var utcConverter = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
            v => v.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v, DateTimeKind.Utc),
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

        var nullableUtcConverter = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime?, DateTime?>(
            v => v.HasValue ? (v.Value.Kind == DateTimeKind.Utc ? v.Value : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc)) : v,
            v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTime))
                    property.SetValueConverter(utcConverter);
                else if (property.ClrType == typeof(DateTime?))
                    property.SetValueConverter(nullableUtcConverter);
            }
        }
    }

    // Entity types we deliberately don't audit — Identity's own tables (too noisy / not business data)
    // and AuditLog itself (would recurse).
    private static readonly HashSet<Type> ExcludedFromAudit = new()
    {
        typeof(AuditLog),
        typeof(Microsoft.AspNetCore.Identity.IdentityRole),
        typeof(Microsoft.AspNetCore.Identity.IdentityUserRole<string>),
        typeof(Microsoft.AspNetCore.Identity.IdentityUserClaim<string>),
        typeof(Microsoft.AspNetCore.Identity.IdentityUserLogin<string>),
        typeof(Microsoft.AspNetCore.Identity.IdentityUserToken<string>),
        typeof(Microsoft.AspNetCore.Identity.IdentityRoleClaim<int>)
    };

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var auditEntries = BuildAuditEntries();
        var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

        if (auditEntries.Count > 0)
        {
            AuditLogs.AddRange(auditEntries);
            await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        return result;
    }

    private List<AuditLog> BuildAuditEntries()
    {
        var userId = _httpContextAccessor?.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        var userName = _httpContextAccessor?.HttpContext?.User?.FindFirstValue("fullName") ?? "System";

        var logs = new List<AuditLog>();

        foreach (var entry in ChangeTracker.Entries())
        {
            if (ExcludedFromAudit.Contains(entry.Entity.GetType())) continue;
            if (entry.Entity is ApplicationUser) continue; // user records handled separately, avoid PII noise
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted)) continue;

            var entityName = entry.Entity.GetType().Name;
            var entityId = GetEntityId(entry);

            string? summary = entry.State switch
            {
                EntityState.Added => "Record created",
                EntityState.Deleted => "Record deleted",
                EntityState.Modified => BuildChangeSummary(entry),
                _ => null
            };

            // Skip Modified entries where nothing meaningful actually changed (e.g. a no-op save)
            if (entry.State == EntityState.Modified && string.IsNullOrEmpty(summary)) continue;

            logs.Add(new AuditLog
            {
                UserId = userId,
                UserName = userName,
                Action = entry.State switch
                {
                    EntityState.Added => AuditAction.Created,
                    EntityState.Deleted => AuditAction.Deleted,
                    _ => AuditAction.Updated
                },
                EntityName = entityName,
                EntityId = entityId,
                Summary = summary
            });
        }

        return logs;
    }

    private static string GetEntityId(EntityEntry entry)
    {
        var pk = entry.Metadata.FindPrimaryKey();
        if (pk == null) return "";
        var values = pk.Properties.Select(p => entry.Property(p.Name).CurrentValue?.ToString() ?? "");
        return string.Join(",", values);
    }

    private static string? BuildChangeSummary(EntityEntry entry)
    {
        var sb = new StringBuilder();
        foreach (var prop in entry.Properties)
        {
            if (!prop.IsModified) continue;
            var original = prop.OriginalValue;
            var current = prop.CurrentValue;
            if (Equals(original, current)) continue;
            if (sb.Length > 0) sb.Append(", ");
            sb.Append($"{prop.Metadata.Name}: {original} -> {current}");
        }
        return sb.Length > 0 ? sb.ToString() : null;
    }
}
