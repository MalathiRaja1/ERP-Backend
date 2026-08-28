using ERP.Api.Entities;

namespace ERP.Api.DTOs.Finance;

public record AccountDto(int Id, string Code, string Name, AccountType Type, decimal Balance);
public record CreateAccountDto(string Code, string Name, AccountType Type);

public record LedgerEntryDto(
    int Id, string AccountCode, string AccountName, DateTime Date,
    decimal Debit, decimal Credit, string? Description, string? ReferenceType, int? ReferenceId);

public record TrialBalanceRowDto(string AccountCode, string AccountName, AccountType Type, decimal TotalDebit, decimal TotalCredit, decimal Balance);
