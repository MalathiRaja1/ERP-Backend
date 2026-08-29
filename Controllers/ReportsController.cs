using ERP.Api.Data;
using ERP.Api.DTOs.Reports;
using ERP.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public ReportsController(ApplicationDbContext db) => _db = db;

    // Profit & Loss for a date range. Revenue accounts carry a normal Credit balance (Credit - Debit);
    // Expense accounts carry a normal Debit balance (Debit - Credit). Net Profit = Revenue - Expenses.
    [HttpGet("profit-loss")]
    [Authorize(Roles = "Admin,Accountant")]
    public async Task<ActionResult<ProfitLossDto>> ProfitLoss([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var fromDate = DateTime.SpecifyKind((from ?? DateTime.UtcNow.AddMonths(-1)).Date, DateTimeKind.Utc);
        var toDate = DateTime.SpecifyKind((to ?? DateTime.UtcNow).Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);

        var accounts = await _db.Accounts
            .Include(a => a.LedgerEntries.Where(l => l.Date >= fromDate && l.Date <= toDate))
            .Where(a => a.Type == AccountType.Revenue || a.Type == AccountType.Expense)
            .ToListAsync();

        var revenueLines = accounts.Where(a => a.Type == AccountType.Revenue)
            .Select(a => new ProfitLossLineDto(a.Code, a.Name, a.LedgerEntries.Sum(l => l.Credit) - a.LedgerEntries.Sum(l => l.Debit)))
            .Where(l => l.Amount != 0)
            .OrderBy(l => l.AccountCode)
            .ToList();

        var expenseLines = accounts.Where(a => a.Type == AccountType.Expense)
            .Select(a => new ProfitLossLineDto(a.Code, a.Name, a.LedgerEntries.Sum(l => l.Debit) - a.LedgerEntries.Sum(l => l.Credit)))
            .Where(l => l.Amount != 0)
            .OrderBy(l => l.AccountCode)
            .ToList();

        var totalRevenue = revenueLines.Sum(l => l.Amount);
        var totalExpenses = expenseLines.Sum(l => l.Amount);

        return Ok(new ProfitLossDto(fromDate, toDate, revenueLines, totalRevenue, expenseLines, totalExpenses, totalRevenue - totalExpenses));
    }

    // Balance Sheet as of a point in time (defaults to now). Assets carry a normal Debit balance;
    // Liabilities and Equity carry a normal Credit balance. Retained Earnings plugs in all-time
    // net profit not yet closed into a named Equity account, so Assets = Liabilities + Equity + Retained Earnings.
    [HttpGet("balance-sheet")]
    [Authorize(Roles = "Admin,Accountant")]
    public async Task<ActionResult<BalanceSheetDto>> BalanceSheet([FromQuery] DateTime? asOf)
    {
        var asOfDate = DateTime.SpecifyKind((asOf ?? DateTime.UtcNow).Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);

        var accounts = await _db.Accounts
            .Include(a => a.LedgerEntries.Where(l => l.Date <= asOfDate))
            .ToListAsync();

        var assets = accounts.Where(a => a.Type == AccountType.Asset)
            .Select(a => new BalanceSheetLineDto(a.Code, a.Name, a.LedgerEntries.Sum(l => l.Debit) - a.LedgerEntries.Sum(l => l.Credit)))
            .OrderBy(l => l.AccountCode).ToList();

        var liabilities = accounts.Where(a => a.Type == AccountType.Liability)
            .Select(a => new BalanceSheetLineDto(a.Code, a.Name, a.LedgerEntries.Sum(l => l.Credit) - a.LedgerEntries.Sum(l => l.Debit)))
            .OrderBy(l => l.AccountCode).ToList();

        var equity = accounts.Where(a => a.Type == AccountType.Equity)
            .Select(a => new BalanceSheetLineDto(a.Code, a.Name, a.LedgerEntries.Sum(l => l.Credit) - a.LedgerEntries.Sum(l => l.Debit)))
            .OrderBy(l => l.AccountCode).ToList();

        var revenueTotal = accounts.Where(a => a.Type == AccountType.Revenue).Sum(a => a.LedgerEntries.Sum(l => l.Credit) - a.LedgerEntries.Sum(l => l.Debit));
        var expenseTotal = accounts.Where(a => a.Type == AccountType.Expense).Sum(a => a.LedgerEntries.Sum(l => l.Debit) - a.LedgerEntries.Sum(l => l.Credit));
        var retainedEarnings = revenueTotal - expenseTotal;

        var totalAssets = assets.Sum(l => l.Balance);
        var totalLiabilities = liabilities.Sum(l => l.Balance);
        var totalEquity = equity.Sum(l => l.Balance);
        var isBalanced = Math.Abs(totalAssets - (totalLiabilities + totalEquity + retainedEarnings)) < 0.01m;

        return Ok(new BalanceSheetDto(asOfDate, assets, totalAssets, liabilities, totalLiabilities, equity, totalEquity, retainedEarnings, isBalanced));
    }

    // Monthly sales total for the last N months, driven by Invoice issue dates — feeds the dashboard trend chart.
    [HttpGet("sales-trend")]
    public async Task<ActionResult<List<SalesTrendPointDto>>> SalesTrend([FromQuery] int months = 6)
    {
        var start = DateTime.SpecifyKind(DateTime.UtcNow.AddMonths(-months + 1).Date, DateTimeKind.Utc);
        var invoices = await _db.Invoices.Where(i => i.IssueDate >= start).ToListAsync();

        var points = invoices
            .GroupBy(i => new { i.IssueDate.Year, i.IssueDate.Month })
            .Select(g => new SalesTrendPointDto($"{g.Key.Year}-{g.Key.Month:D2}", g.Sum(i => i.TotalAmount)))
            .OrderBy(p => p.Period)
            .ToList();

        return Ok(points);
    }

    // Current stock value per product (Quantity x UnitPrice) — feeds the dashboard inventory chart.
    [HttpGet("inventory-valuation")]
    public async Task<ActionResult<List<InventoryValuationLineDto>>> InventoryValuation()
    {
        var products = await _db.Products
            .Include(p => p.StockItems)
            .Where(p => p.IsActive)
            .ToListAsync();

        var lines = products
            .Select(p => new InventoryValuationLineDto(
                p.Sku, p.Name, p.StockItems.Sum(s => s.Quantity), p.UnitPrice,
                p.StockItems.Sum(s => s.Quantity) * p.UnitPrice))
            .OrderByDescending(l => l.TotalValue)
            .ToList();

        return Ok(lines);
    }
}
