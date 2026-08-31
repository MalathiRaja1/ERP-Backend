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
    public QuotationsController(ApplicationDbContext db, IPdfService pdf)
    {
        _db = db;
        _pdf = pdf;
    }

    private static QuotationDto ToDto(Quotation q) => new(
        q.Id, q.QuotationNumber, q.CustomerId, q.Customer?.Name ?? "",
        q.QuotationDate, q.ValidUntil, q.Status, q.TotalAmount, q.Notes, q.ConvertedSalesOrderId,
        q.Items.Select(i => new QuotationItemDto(
            i.Id, i.ProductId, i.Product?.Name ?? "", i.Quantity, i.UnitPrice, i.Quantity * i.UnitPrice)).ToList());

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

    [HttpPost]
    [Authorize(Roles = "Admin,SalesExecutive")]
    public async Task<ActionResult<QuotationDto>> Create(CreateQuotationDto dto)
    {
        if (dto.Items.Count == 0) return BadRequest("A quotation needs at least one line item.");

        var quotation = new Quotation
        {
            QuotationNumber = $"QT-{DateTime.UtcNow:yyyyMMddHHmmss}",
            CustomerId = dto.CustomerId,
            ValidUntil = DateTime.SpecifyKind(dto.ValidUntil, DateTimeKind.Utc),
            Notes = dto.Notes,
            CreatedByUserId = User.FindFirst("sub")?.Value,
            Items = dto.Items.Select(i => new QuotationItem
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList()
        };
        quotation.TotalAmount = quotation.Items.Sum(i => i.Quantity * i.UnitPrice);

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

    // Converts an Accepted quotation into a draft SalesOrder carrying over its line items.
    [HttpPost("{id}/convert-to-order")]
    [Authorize(Roles = "Admin,SalesExecutive")]
    public async Task<IActionResult> ConvertToOrder(int id)
    {
        var quotation = await _db.Quotations.Include(q => q.Items).FirstOrDefaultAsync(q => q.Id == id);
        if (quotation is null) return NotFound();
        if (quotation.ConvertedSalesOrderId is not null) return Conflict("Quotation already converted.");
        if (quotation.Status != QuotationStatus.Accepted) return BadRequest("Only Accepted quotations can be converted.");

        var order = new SalesOrder
        {
            OrderNumber = $"SO-{DateTime.UtcNow:yyyyMMddHHmmss}",
            CustomerId = quotation.CustomerId,
            Status = SalesOrderStatus.Draft,
            TotalAmount = quotation.TotalAmount,
            CreatedByUserId = User.FindFirst("sub")?.Value,
            Items = quotation.Items.Select(i => new SalesOrderItem
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList()
        };

        _db.SalesOrders.Add(order);
        await _db.SaveChangesAsync();

        quotation.ConvertedSalesOrderId = order.Id;
        await _db.SaveChangesAsync();

        return Ok(new { order.Id, order.OrderNumber });
    }

    // Renders a printable PDF quotation — line items, total, notes.
    [HttpGet("{id}/pdf")]
    public async Task<IActionResult> DownloadPdf(int id)
    {
        var quotation = await _db.Quotations
            .Include(q => q.Customer)
            .Include(q => q.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(q => q.Id == id);

        if (quotation is null) return NotFound();

        var bytes = _pdf.GenerateQuotationPdf(quotation);
        return File(bytes, "application/pdf", $"{quotation.QuotationNumber}.pdf");
    }
}
