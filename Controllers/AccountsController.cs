using ERP.Api.Data;
using ERP.Api.DTOs.Finance;
using ERP.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AccountsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public AccountsController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<AccountDto>>> GetAll()
    {
        var accounts = await _db.Accounts.Include(a => a.LedgerEntries).ToListAsync();

        return Ok(accounts
            .OrderBy(a => a.Code)
            .Select(a => new AccountDto(
                a.Id, a.Code, a.Name, a.Type,
                a.LedgerEntries.Sum(l => l.Debit) - a.LedgerEntries.Sum(l => l.Credit))));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Accountant")]
    public async Task<ActionResult<AccountDto>> Create(CreateAccountDto dto)
    {
        if (await _db.Accounts.AnyAsync(a => a.Code == dto.Code))
            return Conflict($"Account code '{dto.Code}' already exists.");

        var account = new Account { Code = dto.Code, Name = dto.Name, Type = dto.Type };
        _db.Accounts.Add(account);
        await _db.SaveChangesAsync();

        return Ok(new AccountDto(account.Id, account.Code, account.Name, account.Type, 0));
    }

    // Convenience endpoint: creates the standard accounts the system posts against automatically
    // (Cash 1000, Bank 1010, Accounts Receivable 1100, Sales Revenue 4000, Salary Expense 5000),
    // skipping any that already exist.
    [HttpPost("seed-standard")]
    [Authorize(Roles = "Admin,Accountant")]
    public async Task<IActionResult> SeedStandard()
    {
        var standard = new (string Code, string Name, AccountType Type)[]
       {
            ("1000", "Cash", AccountType.Asset),
            ("1010", "Bank", AccountType.Asset),
            ("1100", "Accounts Receivable", AccountType.Asset),
            ("4000", "Sales Revenue", AccountType.Revenue),
            ("5000", "Salary Expense", AccountType.Expense),
            ("2000", "Accounts Payable", AccountType.Liability),
            ("5100", "Purchase Expense", AccountType.Expense)
       };


        var created = new List<string>();
        foreach (var (code, name, type) in standard)
        {
            if (!await _db.Accounts.AnyAsync(a => a.Code == code))
            {
                _db.Accounts.Add(new Account { Code = code, Name = name, Type = type });
                created.Add(code);
            }
        }
        await _db.SaveChangesAsync();

        return Ok(new { Created = created, Message = created.Count == 0 ? "All standard accounts already exist." : $"Created {created.Count} account(s)." });
    }
}
