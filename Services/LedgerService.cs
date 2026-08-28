using ERP.Api.Data;
using ERP.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Services;

// Standard chart-of-accounts codes the system posts against automatically.
// These accounts must exist (create them once via POST /api/accounts, or the seed-standard endpoint)
// before invoices/payments/payroll can post.
public static class StandardAccounts
{
    public const string AccountsReceivable = "1100";
    public const string Cash = "1000";
    public const string Bank = "1010";
    public const string SalesRevenue = "4000";
    public const string SalaryExpense = "5000";
}

public interface ILedgerService
{
    // Posts a balanced double-entry pair: debits `debitCode`, credits `creditCode`, both for `amount`.
    // Throws InvalidOperationException (caught by controllers and surfaced as a 400) if either account is missing.
    Task PostEntryAsync(string debitCode, string creditCode, decimal amount, string description, string referenceType, int referenceId);
}

public class LedgerService : ILedgerService
{
    private readonly ApplicationDbContext _db;
    public LedgerService(ApplicationDbContext db) => _db = db;

    public async Task PostEntryAsync(string debitCode, string creditCode, decimal amount, string description, string referenceType, int referenceId)
    {
        var debitAccount = await _db.Accounts.FirstOrDefaultAsync(a => a.Code == debitCode)
            ?? throw new InvalidOperationException($"Account '{debitCode}' not found. Set up your Chart of Accounts first.");

        var creditAccount = await _db.Accounts.FirstOrDefaultAsync(a => a.Code == creditCode)
            ?? throw new InvalidOperationException($"Account '{creditCode}' not found. Set up your Chart of Accounts first.");

        var date = DateTime.UtcNow;

        _db.LedgerEntries.Add(new LedgerEntry
        {
            AccountId = debitAccount.Id, Date = date, Debit = amount, Credit = 0,
            Description = description, ReferenceType = referenceType, ReferenceId = referenceId
        });

        _db.LedgerEntries.Add(new LedgerEntry
        {
            AccountId = creditAccount.Id, Date = date, Debit = 0, Credit = amount,
            Description = description, ReferenceType = referenceType, ReferenceId = referenceId
        });

        await _db.SaveChangesAsync();
    }
}
