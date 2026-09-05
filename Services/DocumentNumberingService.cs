using ERP.Api.Data;
using ERP.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Services;

public interface IDocumentNumberingService
{
    // Returns the next number for this document type in the current Indian financial year (Apr–Mar),
    // formatted as e.g. "INV/2026-27/0001". Persists the counter so it's safe across restarts.
    Task<string> GetNextNumberAsync(DocumentType type);
}

public class DocumentNumberingService : IDocumentNumberingService
{
    private readonly ApplicationDbContext _db;
    public DocumentNumberingService(ApplicationDbContext db) => _db = db;

    private static string CurrentFinancialYear()
    {
        var today = DateTime.UtcNow;
        // Indian FY runs April 1 – March 31. Jan–Mar belongs to the FY that started the previous April.
        var startYear = today.Month >= 4 ? today.Year : today.Year - 1;
        var endYearShort = (startYear + 1) % 100;
        return $"{startYear}-{endYearShort:D2}";
    }

    private static string Prefix(DocumentType type) => type switch
    {
        DocumentType.Quotation => "QT",
        DocumentType.SalesOrder => "SO",
        DocumentType.Invoice => "INV",
        DocumentType.PurchaseOrder => "PO",
        DocumentType.SupplierBill => "BILL",
        _ => "DOC"
    };


    public async Task<string> GetNextNumberAsync(DocumentType type)
    {
        var fy = CurrentFinancialYear();

        var sequence = await _db.DocumentSequences
            .FirstOrDefaultAsync(s => s.DocumentType == type && s.FinancialYear == fy);

        if (sequence is null)
        {
            sequence = new DocumentSequence { DocumentType = type, FinancialYear = fy, LastNumber = 0 };
            _db.DocumentSequences.Add(sequence);
        }

        sequence.LastNumber += 1;
        await _db.SaveChangesAsync();

        return $"{Prefix(type)}/{fy}/{sequence.LastNumber:D4}";
    }
}
