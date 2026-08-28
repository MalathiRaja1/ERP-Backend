using ERP.Api.Entities;

namespace ERP.Api.DTOs.Sales;

public record SalesOrderItemDto(int Id, int ProductId, string ProductName, int Quantity, decimal UnitPrice, decimal LineTotal);

public record SalesOrderDto(
    int Id, string OrderNumber, int CustomerId, string CustomerName,
    DateTime OrderDate, SalesOrderStatus Status, decimal TotalAmount,
    bool HasInvoice, List<SalesOrderItemDto> Items);

public record UpdateOrderStatusDto(SalesOrderStatus Status);
public record FulfillOrderDto(int WarehouseId);

public record InvoiceDto(
    int Id, string InvoiceNumber, int SalesOrderId, string OrderNumber, string CustomerName,
    DateTime IssueDate, DateTime DueDate, InvoiceStatus Status, decimal TotalAmount,
    decimal AmountPaid, decimal AmountDue);

public record CreateInvoiceDto(int SalesOrderId, DateTime DueDate);

public record RecordPaymentDto(int InvoiceId, decimal Amount, PaymentMethod Method, string? Reference);
