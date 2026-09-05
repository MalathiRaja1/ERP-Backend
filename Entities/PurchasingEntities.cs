namespace ERP.Api.Entities;

public enum PurchaseOrderStatus
{
    Draft,
    Sent,
    Confirmed,
    Received,
    Cancelled
}

public class PurchaseOrder
{
    public int Id { get; set; }
    public string PoNumber { get; set; } = string.Empty;

    public int SupplierId { get; set; }
    public Supplier? Supplier { get; set; }

    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public DateTime? ExpectedDeliveryDate { get; set; }
    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Draft;

    public decimal Subtotal { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstAmount { get; set; }
    public decimal TotalAmount { get; set; }

    public string? CreatedByUserId { get; set; }

    public ICollection<PurchaseOrderItem> Items { get; set; } = new List<PurchaseOrderItem>();
    public SupplierBill? Bill { get; set; }
}

public class PurchaseOrderItem
{
    public int Id { get; set; }

    public int PurchaseOrderId { get; set; }
    public PurchaseOrder? PurchaseOrder { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TaxRatePercent { get; set; }
}

public enum SupplierBillStatus
{
    Unpaid,
    PartiallyPaid,
    Paid,
    Overdue
}

// Accounts Payable — the mirror of Invoice, but for money YOU owe a supplier.
public class SupplierBill
{
    public int Id { get; set; }
    public string BillNumber { get; set; } = string.Empty;

    public int PurchaseOrderId { get; set; }
    public PurchaseOrder? PurchaseOrder { get; set; }

    public DateTime BillDate { get; set; } = DateTime.UtcNow;
    public DateTime DueDate { get; set; }
    public SupplierBillStatus Status { get; set; } = SupplierBillStatus.Unpaid;

    public decimal Subtotal { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstAmount { get; set; }
    public decimal TotalAmount { get; set; }

    public ICollection<SupplierPayment> Payments { get; set; } = new List<SupplierPayment>();
}

public class SupplierPayment
{
    public int Id { get; set; }

    public int SupplierBillId { get; set; }
    public SupplierBill? SupplierBill { get; set; }

    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
    public PaymentMethod Method { get; set; }
    public string? Reference { get; set; }
}
