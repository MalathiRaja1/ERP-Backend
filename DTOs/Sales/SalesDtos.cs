using ERP.Api.Entities;

namespace ERP.Api.DTOs.Sales;

public record CustomerDto(int Id, string Name, string? Email, string? Phone, string? Address, string? Gstin, string? State, decimal CreditLimit);
public record CreateCustomerDto(string Name, string? Email, string? Phone, string? Address, string? Gstin, string? State, decimal CreditLimit);

public record QuotationItemDto(int Id, int ProductId, string ProductName, string? HsnCode, int Quantity, decimal UnitPrice, decimal TaxRatePercent, decimal LineSubtotal, decimal LineTax, decimal LineTotal);
public record CreateQuotationItemDto(int ProductId, int Quantity, decimal UnitPrice);

public record QuotationDto(
    int Id, string QuotationNumber, int CustomerId, string CustomerName,
    DateTime QuotationDate, DateTime ValidUntil, QuotationStatus Status,
    decimal Subtotal, decimal CgstAmount, decimal SgstAmount, decimal IgstAmount, decimal TotalAmount,
    string? Notes, string? TermsAndConditions, int? ConvertedSalesOrderId,
    List<QuotationItemDto> Items);

public record CreateQuotationDto(
    int CustomerId, DateTime ValidUntil, string? Notes, string? TermsAndConditions, List<CreateQuotationItemDto> Items);

public record UpdateQuotationStatusDto(QuotationStatus Status);
