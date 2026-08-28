namespace ERP.Api.DTOs.Dashboard;

public record DashboardDto(
    int LowStockProductCount,
    int PendingLeaveRequestCount,
    int OpenQuotationCount,
    decimal OutstandingInvoiceTotal,
    int OverdueInvoiceCount,
    int PresentTodayCount,
    int TotalActiveEmployeeCount,
    decimal CashAndBankBalance,
    List<LowStockItemDto> LowStockItems);

public record LowStockItemDto(string Sku, string ProductName, int TotalStock, int ReorderLevel);
