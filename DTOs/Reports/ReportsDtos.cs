namespace ERP.Api.DTOs.Reports;

public record ProfitLossLineDto(string AccountCode, string AccountName, decimal Amount);

public record ProfitLossDto(
    DateTime FromDate, DateTime ToDate,
    List<ProfitLossLineDto> Revenue, decimal TotalRevenue,
    List<ProfitLossLineDto> Expenses, decimal TotalExpenses,
    decimal NetProfit);

public record BalanceSheetLineDto(string AccountCode, string AccountName, decimal Balance);

public record BalanceSheetDto(
    DateTime AsOfDate,
    List<BalanceSheetLineDto> Assets, decimal TotalAssets,
    List<BalanceSheetLineDto> Liabilities, decimal TotalLiabilities,
    List<BalanceSheetLineDto> Equity, decimal TotalEquity,
    decimal RetainedEarnings, // net profit not yet allocated to an equity account
    bool IsBalanced);

public record SalesTrendPointDto(string Period, decimal Total);
public record InventoryValuationLineDto(string Sku, string ProductName, int Quantity, decimal UnitPrice, decimal TotalValue);
