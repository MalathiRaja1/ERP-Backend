using ERP.Api.Entities;

namespace ERP.Api.DTOs.Purchasing;

public record PurchaseOrderItemDto(int Id, int ProductId, string ProductName, string? HsnCode, int Quantity, decimal UnitPrice, decimal TaxRatePercent, decimal LineSubtotal, decimal LineTax, decimal LineTotal);
public record CreatePurchaseOrderItemDto(int ProductId, int Quantity, decimal UnitPrice);

public record PurchaseOrderDto(
    int Id, string PoNumber, int SupplierId, string SupplierName,
    DateTime OrderDate, DateTime? ExpectedDeliveryDate, PurchaseOrderStatus Status,
    decimal Subtotal, decimal CgstAmount, decimal SgstAmount, decimal IgstAmount, decimal TotalAmount,
    bool HasBill, List<PurchaseOrderItemDto> Items);

public record CreatePurchaseOrderDto(int SupplierId, DateTime? ExpectedDeliveryDate, List<CreatePurchaseOrderItemDto> Items);
public record UpdatePurchaseOrderStatusDto(PurchaseOrderStatus Status);
public record ReceiveGoodsDto(int WarehouseId);

public record SupplierBillDto(
    int Id, string BillNumber, int PurchaseOrderId, string PoNumber, string SupplierName,
    DateTime BillDate, DateTime DueDate, SupplierBillStatus Status,
    decimal Subtotal, decimal CgstAmount, decimal SgstAmount, decimal IgstAmount, decimal TotalAmount,
    decimal AmountPaid, decimal AmountDue);

public record CreateSupplierBillDto(int PurchaseOrderId, DateTime DueDate);
public record RecordSupplierPaymentDto(int SupplierBillId, decimal Amount, PaymentMethod Method, string? Reference);
