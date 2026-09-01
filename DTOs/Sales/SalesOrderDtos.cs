using ERP.Api.Entities;

namespace ERP.Api.DTOs.Sales;

public record SalesOrderItemDto(int Id, int ProductId, string ProductName, string? HsnCode, int Quantity, decimal UnitPrice, decimal TaxRatePercent, decimal LineSubtotal, decimal LineTax, decimal LineTotal);

public record SalesOrderDto(
    int Id, string OrderNumber, int CustomerId, string CustomerName,
    DateTime OrderDate, SalesOrderStatus Status,
    decimal Subtotal, decimal CgstAmount, decimal SgstAmount, decimal IgstAmount, decimal TotalAmount,
    bool HasInvoice, List<SalesOrderItemDto> Items);

public record UpdateOrderStatusDto(SalesOrderStatus Status);
public record FulfillOrderDto(int WarehouseId);

public record InvoiceDto(
    int Id, string InvoiceNumber, int SalesOrderId, string OrderNumber, string CustomerName,
    DateTime IssueDate, DateTime DueDate, InvoiceStatus Status,
    decimal Subtotal, decimal CgstAmount, decimal SgstAmount, decimal IgstAmount, decimal TotalAmount,
    decimal AmountPaid, decimal AmountDue, string? TermsAndConditions,
    string? Irn, string? AckNumber, DateTime? AckDate);

public record CreateInvoiceDto(int SalesOrderId, DateTime DueDate, string? TermsAndConditions);

public record RecordPaymentDto(int InvoiceId, decimal Amount, PaymentMethod Method, string? Reference);
public record RecordEInvoiceDetailsDto(string Irn, string AckNumber, DateTime AckDate, string? QrCodeData);
