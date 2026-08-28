using ERP.Api.Data;
using ERP.Api.DTOs.Dashboard;
using ERP.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public DashboardController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<DashboardDto>> Get()
    {
        var today = DateTime.UtcNow.Date;

        var products = await _db.Products
            .Include(p => p.StockItems)
            .Where(p => p.IsActive)
            .Select(p => new { p.Sku, p.Name, p.ReorderLevel, Total = p.StockItems.Sum(s => s.Quantity) })
            .ToListAsync();

        var lowStock = products.Where(p => p.Total <= p.ReorderLevel)
            .Select(p => new LowStockItemDto(p.Sku, p.Name, p.Total, p.ReorderLevel))
            .OrderBy(p => p.TotalStock)
            .Take(10)
            .ToList();

        var pendingLeave = await _db.LeaveRequests.CountAsync(l => l.Status == LeaveStatus.Pending);
        var openQuotations = await _db.Quotations.CountAsync(q => q.Status == QuotationStatus.Draft || q.Status == QuotationStatus.Sent);

        var invoices = await _db.Invoices.Include(i => i.Payments)
            .Where(i => i.Status != InvoiceStatus.Paid)
            .ToListAsync();
        var outstandingTotal = invoices.Sum(i => i.TotalAmount - i.Payments.Sum(p => p.Amount));
        var overdueCount = invoices.Count(i => i.DueDate.Date < today);

        var presentToday = await _db.Attendances.CountAsync(a => a.Date == today && a.Status == AttendanceStatus.Present);
        var activeEmployees = await _db.Employees.CountAsync(e => e.IsActive);

        var cashAndBank = await _db.Accounts
            .Where(a => a.Code == "1000" || a.Code == "1010")
            .Include(a => a.LedgerEntries)
            .ToListAsync();
        var cashBalance = cashAndBank.Sum(a => a.LedgerEntries.Sum(l => l.Debit) - a.LedgerEntries.Sum(l => l.Credit));

        return Ok(new DashboardDto(
            lowStock.Count, pendingLeave, openQuotations, outstandingTotal, overdueCount,
            presentToday, activeEmployees, cashBalance, lowStock));
    }
}
