using ERP.Api.Data;
using ERP.Api.DTOs.Sales;
using ERP.Api.Entities;
using ERP.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InvoicesController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly ILedgerService _ledger;
    private readonly IPdfService _pdf;
    private readonly IDocumentNumberingService _numbering;

    public InvoicesController(ApplicationDbContext db, ILedgerService ledger, IPdfService pdf, IDocumentNumberingService numbering)
    {
        _db = db;
        _ledger = ledger;
        _pdf = pdf;
        _numbering = numbering;
    }

    private static InvoiceDto ToDto(Invoice i)
    {
        var paid = i.Payments.Sum(p => p.Amount);
        return new InvoiceDto(
            i.Id, i.InvoiceNumber, i.SalesOrderId, i.SalesOrder?.OrderNumber ?? "",
            i.SalesOrder?.Customer?.Name ?? "", i.IssueDate, i.DueDate, i.Status,
            i.Subtotal, i.CgstAmount, i.SgstAmount, i.IgstAmount, i.TotalAmount,
            paid, i.TotalAmount - paid, i.TermsAndConditions,
            i.Irn, i.AckNumber, i.AckDate);
    }

    [HttpGet]
    public async Task<ActionResult<List<InvoiceDto>>> GetAll([FromQuery] InvoiceStatus? status)
    {
        var query = _db.Invoices
            .Include(i => i.SalesOrder).ThenInclude(o => o!.Customer)
            .Include(i => i.Payments)
            .AsQueryable();

        if (status.HasValue) query = query.Where(i => i.Status == status.Value);

        var invoices = await query.OrderByDescending(i => i.IssueDate).ToListAsync();
        return Ok(invoices.Select(ToDto));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<InvoiceDto>> GetById(int id)
    {
        var invoice = await _db.Invoices
            .Include(i => i.SalesOrder).ThenInclude(o => o!.Customer)
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == id);
        return invoice is null ? NotFound() : Ok(ToDto(invoice));
    }

    // Generates an invoice from a Fulfilled sales order — carries over the order's GST breakdown,
    // issues a proper financial-year invoice number (e.g. INV/2026-27/0001), and posts the ledger.
    [HttpPost]
    [Authorize(Roles = "Admin,SalesExecutive,Accountant")]
    public async Task<ActionResult<InvoiceDto>> Create(CreateInvoiceDto dto)
    {
        var order = await _db.SalesOrders.Include(o => o.Invoice).FirstOrDefaultAsync(o => o.Id == dto.SalesOrderId);
        if (order is null) return NotFound("Sales order not found.");
        if (order.Status != SalesOrderStatus.Fulfilled) return BadRequest("Only Fulfilled orders can be invoiced.");
        if (order.Invoice is not null) return Conflict("This order already has an invoice.");

        var companySettings = await _db.CompanySettings.FirstOrDefaultAsync();
        var invoiceNumber = await _numbering.GetNextNumberAsync(DocumentType.Invoice);

        var invoice = new Invoice
        {
            InvoiceNumber = invoiceNumber,
            SalesOrderId = order.Id,
            DueDate = dto.DueDate,
            Subtotal = order.Subtotal,
            CgstAmount = order.CgstAmount,
            SgstAmount = order.SgstAmount,
            IgstAmount = order.IgstAmount,
            TotalAmount = order.TotalAmount,
            TermsAndConditions = dto.TermsAndConditions ?? companySettings?.DefaultTermsAndConditions
        };
        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync();

        try
        {
            await _ledger.PostEntryAsync(
                StandardAccounts.AccountsReceivable, StandardAccounts.SalesRevenue,
                invoice.TotalAmount, $"Invoice {invoice.InvoiceNumber}", "Invoice", invoice.Id);
        }
        catch (InvalidOperationException ex)
        {
            return Ok(new
            {
                Invoice = ToDto(await _db.Invoices.Include(i => i.SalesOrder).ThenInclude(o => o!.Customer).Include(i => i.Payments).FirstAsync(i => i.Id == invoice.Id)),
                Warning = $"Invoice created, but ledger posting failed: {ex.Message}"
            });
        }

        var saved = await _db.Invoices
            .Include(i => i.SalesOrder).ThenInclude(o => o!.Customer).Include(i => i.Payments)
            .FirstAsync(i => i.Id == invoice.Id);

        return CreatedAtAction(nameof(GetById), new { id = saved.Id }, ToDto(saved));
    }

    // Manual entry point for e-invoice details (IRN/QR) once you generate them yourself via
    // your GSP portal or the government e-invoice portal — this system does not call any
    // live government API to generate these automatically.
    [HttpPost("{id}/record-einvoice")]
    [Authorize(Roles = "Admin,Accountant")]
    public async Task<IActionResult> RecordEInvoiceDetails(int id, RecordEInvoiceDetailsDto dto)
    {
        var invoice = await _db.Invoices.FindAsync(id);
        if (invoice is null) return NotFound();

        invoice.Irn = dto.Irn;
        invoice.AckNumber = dto.AckNumber;
        invoice.AckDate = DateTime.SpecifyKind(dto.AckDate, DateTimeKind.Utc);
        invoice.QrCodeData = dto.QrCodeData;

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("{id}/pdf")]
    public async Task<IActionResult> DownloadPdf(int id)
    {
        var invoice = await _db.Invoices
            .Include(i => i.SalesOrder).ThenInclude(o => o!.Customer)
            .Include(i => i.SalesOrder).ThenInclude(o => o!.Items).ThenInclude(item => item.Product)
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (invoice is null) return NotFound();

        var companySettings = await _db.CompanySettings.FirstOrDefaultAsync() ?? new CompanySettings();
        var bytes = _pdf.GenerateInvoicePdf(invoice, companySettings);
        return File(bytes, "application/pdf", $"{invoice.InvoiceNumber.Replace("/", "-")}.pdf");
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PaymentsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly ILedgerService _ledger;
    public PaymentsController(ApplicationDbContext db, ILedgerService ledger)
    {
        _db = db;
        _ledger = ledger;
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Accountant")]
    public async Task<IActionResult> Record(RecordPaymentDto dto)
    {
        var invoice = await _db.Invoices.Include(i => i.Payments).FirstOrDefaultAsync(i => i.Id == dto.InvoiceId);
        if (invoice is null) return NotFound("Invoice not found.");
        if (dto.Amount <= 0) return BadRequest("Payment amount must be positive.");

        var alreadyPaid = invoice.Payments.Sum(p => p.Amount);
        var due = invoice.TotalAmount - alreadyPaid;
        if (dto.Amount > due) return BadRequest($"Payment exceeds amount due ({due:C}).");

        var payment = new Payment
        {
            InvoiceId = dto.InvoiceId,
            Amount = dto.Amount,
            Method = dto.Method,
            Reference = dto.Reference
        };
        _db.Payments.Add(payment);

        var newPaidTotal = alreadyPaid + dto.Amount;
        invoice.Status = newPaidTotal >= invoice.TotalAmount
            ? InvoiceStatus.Paid
            : InvoiceStatus.PartiallyPaid;

        await _db.SaveChangesAsync();

        var debitCode = dto.Method == PaymentMethod.Cash ? StandardAccounts.Cash : StandardAccounts.Bank;
        string? warning = null;
        try
        {
            await _ledger.PostEntryAsync(
                debitCode, StandardAccounts.AccountsReceivable,
                dto.Amount, $"Payment for invoice {invoice.InvoiceNumber}", "Payment", payment.Id);
        }
        catch (InvalidOperationException ex)
        {
            warning = $"Payment recorded, but ledger posting failed: {ex.Message}";
        }

        return Ok(new { invoice.Id, invoice.Status, AmountDue = invoice.TotalAmount - newPaidTotal, Warning = warning });
    }
}
