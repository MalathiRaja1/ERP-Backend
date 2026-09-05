using System.Security.Claims;
using ERP.Api.Data;
using ERP.Api.DTOs.Purchasing;
using ERP.Api.Entities;
using ERP.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PurchaseOrdersController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IDocumentNumberingService _numbering;
    private readonly ITaxCalculationService _tax;

    public PurchaseOrdersController(ApplicationDbContext db, IDocumentNumberingService numbering, ITaxCalculationService tax)
    {
        _db = db;
        _numbering = numbering;
        _tax = tax;
    }

    private static PurchaseOrderDto ToDto(PurchaseOrder po) => new(
        po.Id, po.PoNumber, po.SupplierId, po.Supplier?.Name ?? "",
        po.OrderDate, po.ExpectedDeliveryDate, po.Status,
        po.Subtotal, po.CgstAmount, po.SgstAmount, po.IgstAmount, po.TotalAmount, po.Bill != null,
        po.Items.Select(i =>
        {
            var lineSubtotal = i.Quantity * i.UnitPrice;
            var lineTax = Math.Round(lineSubtotal * i.TaxRatePercent / 100m, 2);
            return new PurchaseOrderItemDto(i.Id, i.ProductId, i.Product?.Name ?? "", i.Product?.HsnCode, i.Quantity, i.UnitPrice, i.TaxRatePercent, lineSubtotal, lineTax, lineSubtotal + lineTax);
        }).ToList());

    [HttpGet]
    public async Task<ActionResult<List<PurchaseOrderDto>>> GetAll([FromQuery] PurchaseOrderStatus? status)
    {
        var query = _db.PurchaseOrders
            .Include(po => po.Supplier).Include(po => po.Items).ThenInclude(i => i.Product)
            .Include(po => po.Bill)
            .AsQueryable();

        if (status.HasValue) query = query.Where(po => po.Status == status.Value);

        var orders = await query.OrderByDescending(po => po.OrderDate).ToListAsync();
        return Ok(orders.Select(ToDto));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<PurchaseOrderDto>> GetById(int id)
    {
        var po = await _db.PurchaseOrders
            .Include(x => x.Supplier).Include(x => x.Items).ThenInclude(i => i.Product).Include(x => x.Bill)
            .FirstOrDefaultAsync(x => x.Id == id);
        return po is null ? NotFound() : Ok(ToDto(po));
    }

    // Computes GST per line (using each product's tax rate) and splits CGST+SGST vs IGST based
    // on comparing your company's state to the supplier's state — same logic as the sales side.
    [HttpPost]
    [Authorize(Roles = "Admin,InventoryManager")]
    public async Task<ActionResult<PurchaseOrderDto>> Create(CreatePurchaseOrderDto dto)
    {
        if (dto.Items.Count == 0) return BadRequest("A purchase order needs at least one line item.");

        var supplier = await _db.Suppliers.FindAsync(dto.SupplierId);
        if (supplier is null) return NotFound("Supplier not found.");

        var companySettings = await _db.CompanySettings.FirstOrDefaultAsync();
        var companyState = companySettings?.State ?? "";

        var products = await _db.Products.Where(p => dto.Items.Select(i => i.ProductId).Contains(p.Id)).ToListAsync();

        var poNumber = await _numbering.GetNextNumberAsync(DocumentType.PurchaseOrder);

        var po = new PurchaseOrder
        {
            PoNumber = poNumber,
            SupplierId = dto.SupplierId,
            ExpectedDeliveryDate = dto.ExpectedDeliveryDate.HasValue ? DateTime.SpecifyKind(dto.ExpectedDeliveryDate.Value, DateTimeKind.Utc) : null,
            CreatedByUserId = User.FindFirst("sub")?.Value,
            Items = dto.Items.Select(i =>
            {
                var product = products.First(p => p.Id == i.ProductId);
                return new PurchaseOrderItem
                {
                    ProductId = i.ProductId,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    TaxRatePercent = product.TaxRatePercent
                };
            }).ToList()
        };

        decimal subtotal = 0, cgst = 0, sgst = 0, igst = 0;
        foreach (var item in po.Items)
        {
            var lineSubtotal = item.Quantity * item.UnitPrice;
            var breakdown = _tax.Calculate(lineSubtotal, item.TaxRatePercent, companyState, supplier.State);
            subtotal += lineSubtotal;
            cgst += breakdown.Cgst;
            sgst += breakdown.Sgst;
            igst += breakdown.Igst;
        }

        po.Subtotal = subtotal;
        po.CgstAmount = cgst;
        po.SgstAmount = sgst;
        po.IgstAmount = igst;
        po.TotalAmount = subtotal + cgst + sgst + igst;

        _db.PurchaseOrders.Add(po);
        await _db.SaveChangesAsync();

        var saved = await _db.PurchaseOrders.Include(x => x.Supplier).Include(x => x.Items).ThenInclude(i => i.Product)
            .FirstAsync(x => x.Id == po.Id);

        return CreatedAtAction(nameof(GetById), new { id = saved.Id }, ToDto(saved));
    }

    [HttpPatch("{id}/status")]
    [Authorize(Roles = "Admin,InventoryManager")]
    public async Task<IActionResult> UpdateStatus(int id, UpdatePurchaseOrderStatusDto dto)
    {
        var po = await _db.PurchaseOrders.FindAsync(id);
        if (po is null) return NotFound();

        if (po.Status is PurchaseOrderStatus.Received or PurchaseOrderStatus.Cancelled)
            return BadRequest($"Order is already {po.Status} and cannot be changed.");

        po.Status = dto.Status;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // Receiving goods adds stock IN for every line item (the mirror of Sales Order Fulfill,
    // which takes stock OUT) and marks the PO Received.
    [HttpPost("{id}/receive")]
    [Authorize(Roles = "Admin,InventoryManager")]
    public async Task<IActionResult> ReceiveGoods(int id, ReceiveGoodsDto dto)
    {
        var po = await _db.PurchaseOrders.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id);
        if (po is null) return NotFound();
        if (po.Status != PurchaseOrderStatus.Confirmed)
            return BadRequest("Only Confirmed purchase orders can be received. Confirm it first.");

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        foreach (var item in po.Items)
        {
            var stock = await _db.StockItems
                .FirstOrDefaultAsync(s => s.ProductId == item.ProductId && s.WarehouseId == dto.WarehouseId);

            if (stock is null)
            {
                stock = new StockItem { ProductId = item.ProductId, WarehouseId = dto.WarehouseId, Quantity = 0 };
                _db.StockItems.Add(stock);
            }
            stock.Quantity += item.Quantity;

            _db.StockMovements.Add(new StockMovement
            {
                ProductId = item.ProductId,
                WarehouseId = dto.WarehouseId,
                Type = StockMovementType.In,
                Quantity = item.Quantity,
                Reference = po.PoNumber,
                CreatedByUserId = userId
            });
        }

        po.Status = PurchaseOrderStatus.Received;
        await _db.SaveChangesAsync();

        return Ok(new { po.Id, po.Status });
    }
}
