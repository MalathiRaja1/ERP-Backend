using ERP.Api.Data;
using ERP.Api.DTOs.Finance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LedgerController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public LedgerController(ApplicationDbContext db) => _db = db;

    // Raw journal — every debit/credit line posted by the system, newest first
    [HttpGet("entries")]
    [Authorize(Roles = "Admin,Accountant")]
    public async Task<ActionResult<List<LedgerEntryDto>>> GetEntries([FromQuery] int? accountId, [FromQuery] string? referenceType)
    {
        var query = _db.LedgerEntries.Include(l => l.Account).AsQueryable();
        if (accountId.HasValue) query = query.Where(l => l.AccountId == accountId.Value);
        if (!string.IsNullOrWhiteSpace(referenceType)) query = query.Where(l => l.ReferenceType == referenceType);

        var entries = await query.OrderByDescending(l => l.Date).Take(500).ToListAsync();

        return Ok(entries.Select(l => new LedgerEntryDto(
            l.Id, l.Account?.Code ?? "", l.Account?.Name ?? "", l.Date,
            l.Debit, l.Credit, l.Description, l.ReferenceType, l.ReferenceId)));
    }

    // Trial balance — one row per account with totals, should always balance (sum debit == sum credit)
    [HttpGet("trial-balance")]
    [Authorize(Roles = "Admin,Accountant")]
    public async Task<ActionResult<List<TrialBalanceRowDto>>> TrialBalance()
    {
        var accounts = await _db.Accounts.Include(a => a.LedgerEntries).OrderBy(a => a.Code).ToListAsync();

        return Ok(accounts.Select(a => new TrialBalanceRowDto(
            a.Code, a.Name, a.Type,
            a.LedgerEntries.Sum(l => l.Debit),
            a.LedgerEntries.Sum(l => l.Credit),
            a.LedgerEntries.Sum(l => l.Debit) - a.LedgerEntries.Sum(l => l.Credit))));
    }
}
