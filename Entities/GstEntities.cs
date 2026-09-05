namespace ERP.Api.Entities;

// Singleton — always exactly one row (Id = 1). Holds the business's own GST details,
// used to determine intra-state (CGST+SGST) vs inter-state (IGST) tax on every invoice/quotation.
public class CompanySettings
{
    public int Id { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string Gstin { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty; // must match a customer's State to be treated as intra-state
    public string? DefaultTermsAndConditions { get; set; }
}

public enum DocumentType
{
    Quotation,
    SalesOrder,
    Invoice,
    PurchaseOrder,
    SupplierBill
}

// Tracks the last sequential number issued per document type per Indian financial year (Apr–Mar),
// so numbers come out as e.g. INV/2026-27/0001 instead of a timestamp.
public class DocumentSequence
{
    public int Id { get; set; }
    public DocumentType DocumentType { get; set; }
    public string FinancialYear { get; set; } = string.Empty; // e.g. "2026-27"
    public int LastNumber { get; set; }
}
