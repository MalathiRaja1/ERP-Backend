namespace ERP.Api.Entities;

public enum AccountType
{
    Asset,
    Liability,
    Equity,
    Revenue,
    Expense
}

public class Account
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty; // e.g. "1000"
    public string Name { get; set; } = string.Empty; // e.g. "Accounts Receivable"
    public AccountType Type { get; set; }

    public ICollection<LedgerEntry> LedgerEntries { get; set; } = new List<LedgerEntry>();
}

// Double-entry style ledger: every business event posts matching debit/credit entries
public class LedgerEntry
{
    public int Id { get; set; }

    public int AccountId { get; set; }
    public Account? Account { get; set; }

    public DateTime Date { get; set; } = DateTime.UtcNow;
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public string? Description { get; set; }
    public string? ReferenceType { get; set; } // "Invoice", "Payment", "Payroll"
    public int? ReferenceId { get; set; }
}

public enum PaymentMethod
{
    Cash,
    BankTransfer,
    Card,
    Cheque,
    Other
}

public class Payment
{
    public int Id { get; set; }

    public int InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }

    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
    public PaymentMethod Method { get; set; }
    public string? Reference { get; set; }
}
