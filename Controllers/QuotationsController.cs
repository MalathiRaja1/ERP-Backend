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
public class QuotationsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IPdfService _pdf;
    private readonly IDocumentNumberingService _numbering;
    private readonly ITaxCalculationService _tax;

    public QuotationsController(ApplicationDbContext db, IPdfService pdf, IDocumentNumberingService numbering, ITaxCalculationService tax)
    {
        _db = db;
        _pdf = pdf;
        _numbering = numbering;
        _tax = tax;
    }

    private static QuotationDto ToDto(Quotation q) => new(
        q.Id, q.QuotationNumber, q.CustomerId, q.Customer?.Name ?? "",
        q.QuotationDate, q.ValidUntil, q.Status,
        q.Subtotal, q.CgstAmount, q.SgstAmount, q.IgstAmount, q.TotalAmount,
        q.Notes, q.TermsAndConditions, q.ConvertedSalesOrderId,
        q.Items.Select(i => new QuotationItemDto(
            i.Id, i.ProductId, i.Product?.Name ?? "", i.Product?.HsnCode, i.Quantity, i.UnitPrice, i.TaxRatePercent,
            i.Quantity * i.UnitPrice,
            Math.Round(i.Quantity * i.UnitPrice * i.TaxRatePercent / 100m, 2),
            i.Quantity * i.UnitPrice + Math.Round(i.Quantity * i.UnitPrice * i.TaxRatePercent / 100m, 2)
        )).ToList());

    [HttpGet]
    public async Task<ActionResult<List<QuotationDto>>> GetAll([FromQuery] QuotationStatus? status)
    {
        var query = _db.Quotations.Include(q => q.Customer).Include(q => q.Items).ThenInclude(i => i.Product).AsQueryable();
        if (status.HasValue) query = query.Where(q => q.Status == status.Value);

        var quotations = await query.OrderByDescending(q => q.QuotationDate).ToListAsync();
        return Ok(quotations.Select(ToDto));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<QuotationDto>> GetById(int id)
    {
        var q = await _db.Quotations.Include(x => x.Customer).Include(x => x.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(x => x.Id == id);
        return q is null ? NotFound() : Ok(ToDto(q));
    }

    // Computes GST per line (based on each product's own tax rate and HSN), splits into
    // CGST+SGST (same state as company) or IGST (different state), and issues a proper
    // financial-year sequential number (e.g. QT/2026-27/0001) instead of a timestamp.
    [HttpPost]
    [Authorize(Roles = "Admin,SalesExecutive")]
    public async Task<ActionResult<QuotationDto>> Create(CreateQuotationDto dto)
    {
        if (dto.Items.Count == 0) return BadRequest("A quotation needs at least one line item.");

        var customer = await _db.Customers.FindAsync(dto.CustomerId);
        if (customer is null) return NotFound("Customer not found.");

        var companySettings = await _db.CompanySettings.FirstOrDefaultAsync();
        var companyState = companySettings?.State ?? "";

        var products = await _db.Products.Where(p => dto.Items.Select(i => i.ProductId).Contains(p.Id)).ToListAsync();

        var quotationNumber = await _numbering.GetNextNumberAsync(DocumentType.Quotation);

        var quotation = new Quotation
        {
            QuotationNumber = quotationNumber,
            CustomerId = dto.CustomerId,
            ValidUntil = DateTime.SpecifyKind(dto.ValidUntil, DateTimeKind.Utc),
            Notes = dto.Notes,
            TermsAndConditions = dto.TermsAndConditions ?? companySettings?.DefaultTermsAndConditions,
            CreatedByUserId = User.FindFirst("sub")?.Value,
            Items = dto.Items.Select(i =>
            {
                var product = products.First(p => p.Id == i.ProductId);
                return new QuotationItem
                {
                    ProductId = i.ProductId,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    TaxRatePercent = product.TaxRatePercent
                };
            }).ToList()
        };

        decimal subtotal = 0, cgst = 0, sgst = 0, igst = 0;
        foreach (var item in quotation.Items)
        {
            var lineSubtotal = item.Quantity * item.UnitPrice;
            var breakdown = _tax.Calculate(lineSubtotal, item.TaxRatePercent, companyState, customer.State);
            subtotal += lineSubtotal;
            cgst += breakdown.Cgst;
            sgst += breakdown.Sgst;
            igst += breakdown.Igst;
        }

        quotation.Subtotal = subtotal;
        quotation.CgstAmount = cgst;
        quotation.SgstAmount = sgst;
        quotation.IgstAmount = igst;
        quotation.TotalAmount = subtotal + cgst + sgst + igst;

        _db.Quotations.Add(quotation);
        await _db.SaveChangesAsync();

        var saved = await _db.Quotations.Include(q => q.Customer).Include(q => q.Items).ThenInclude(i => i.Product)
            .FirstAsync(q => q.Id == quotation.Id);

        return CreatedAtAction(nameof(GetById), new { id = saved.Id }, ToDto(saved));
    }

    [HttpPatch("{id}/status")]
    [Authorize(Roles = "Admin,SalesExecutive")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateQuotationStatusDto dto)
    {
        var quotation = await _db.Quotations.FindAsync(id);
        if (quotation is null) return NotFound();

        quotation.Status = dto.Status;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // Converts an Accepted quotation into a draft SalesOrder, carrying over line items AND
    // the already-computed tax breakdown (so the order doesn't need to recalculate GST).
    [HttpPost("{id}/convert-to-order")]
    [Authorize(Roles = "Admin,SalesExecutive")]
    public async Task<IActionResult> ConvertToOrder(int id)
    {
        var quotation = await _db.Quotations.Include(q => q.Items).FirstOrDefaultAsync(q => q.Id == id);
        if (quotation is null) return NotFound();
        if (quotation.ConvertedSalesOrderId is not null) return Conflict("Quotation already converted.");
        if (quotation.Status != QuotationStatus.Accepted) return BadRequest("Only Accepted quotations can be converted.");

        var orderNumber = await _numbering.GetNextNumberAsync(DocumentType.SalesOrder);

        var order = new SalesOrder
        {
            OrderNumber = orderNumber,
            CustomerId = quotation.CustomerId,
            Status = SalesOrderStatus.Draft,
            Subtotal = quotation.Subtotal,
            CgstAmount = quotation.CgstAmount,
            SgstAmount = quotation.SgstAmount,
            IgstAmount = quotation.IgstAmount,
            TotalAmount = quotation.TotalAmount,
            CreatedByUserId = User.FindFirst("sub")?.Value,
            Items = quotation.Items.Select(i => new SalesOrderItem
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                TaxRatePercent = i.TaxRatePercent
            }).ToList()
        };

        _db.SalesOrders.Add(order);
        await _db.SaveChangesAsync();

        quotation.ConvertedSalesOrderId = order.Id;
        await _db.SaveChangesAsync();

        return Ok(new { order.Id, order.OrderNumber });
    }

    [HttpGet("{id}/pdf")]
    public async Task<IActionResult> DownloadPdf(int id)
    {
        var quotation = await _db.Quotations
            .Include(q => q.Customer)
            .Include(q => q.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(q => q.Id == id);

        if (quotation is null) return NotFound();

        var companySettings = await _db.CompanySettings.FirstOrDefaultAsync() ?? new CompanySettings();
        var bytes = _pdf.GenerateQuotationPdf(quotation, companySettings);
        return File(bytes, "application/pdf", $"{quotation.QuotationNumber.Replace("/", "-")}.pdf");
    }
}
