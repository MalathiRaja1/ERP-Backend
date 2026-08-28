using ERP.Api.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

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

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // --- Decimal precision (avoids the truncation warnings) ---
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

        // --- Restrict delete behavior to avoid multiple-cascade-path errors on SQL Server ---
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
            .HasIndex(a => new { a.EmployeeId, a.Date }).IsUnique(); // one record per employee per day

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

        // Unique business keys
        builder.Entity<Product>().HasIndex(p => p.Sku).IsUnique();
        builder.Entity<Quotation>().HasIndex(q => q.QuotationNumber).IsUnique();
        builder.Entity<SalesOrder>().HasIndex(s => s.OrderNumber).IsUnique();
        builder.Entity<Invoice>().HasIndex(i => i.InvoiceNumber).IsUnique();
        builder.Entity<Account>().HasIndex(a => a.Code).IsUnique();
        builder.Entity<Employee>().HasIndex(e => e.EmployeeCode).IsUnique();


        // Postgres requires DateTime values tagged as UTC for 'timestamp with time zone' columns.
        // This converter automatically stamps every DateTime property as UTC on save/read,
        // so individual controllers don't need to do it manually.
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
}
