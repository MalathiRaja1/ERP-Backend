using System.Security.Claims;
using ERP.Api.Data;
using ERP.Api.DTOs.Sales;
using ERP.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SalesOrdersController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public SalesOrdersController(ApplicationDbContext db) => _db = db;

    private static SalesOrderDto ToDto(SalesOrder o) => new(
        o.Id, o.OrderNumber, o.CustomerId, o.Customer?.Name ?? "",
        o.OrderDate, o.Status,
        o.Subtotal, o.CgstAmount, o.SgstAmount, o.IgstAmount, o.TotalAmount, o.Invoice != null,
        o.Items.Select(i =>
        {
            var lineSubtotal = i.Quantity * i.UnitPrice;
            var lineTax = Math.Round(lineSubtotal * i.TaxRatePercent / 100m, 2);
            return new SalesOrderItemDto(i.Id, i.ProductId, i.Product?.Name ?? "", i.Product?.HsnCode, i.Quantity, i.UnitPrice, i.TaxRatePercent, lineSubtotal, lineTax, lineSubtotal + lineTax);
        }).ToList());

    [HttpGet]
    public async Task<ActionResult<List<SalesOrderDto>>> GetAll([FromQuery] SalesOrderStatus? status)
    {
        var query = _db.SalesOrders
            .Include(o => o.Customer).Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Invoice)
            .AsQueryable();

        if (status.HasValue) query = query.Where(o => o.Status == status.Value);

        var orders = await query.OrderByDescending(o => o.OrderDate).ToListAsync();
        return Ok(orders.Select(ToDto));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<SalesOrderDto>> GetById(int id)
    {
        var o = await _db.SalesOrders
            .Include(x => x.Customer).Include(x => x.Items).ThenInclude(i => i.Product).Include(x => x.Invoice)
            .FirstOrDefaultAsync(x => x.Id == id);
        return o is null ? NotFound() : Ok(ToDto(o));
    }

    [HttpPatch("{id}/status")]
    [Authorize(Roles = "Admin,SalesExecutive")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateOrderStatusDto dto)
    {
        var order = await _db.SalesOrders.FindAsync(id);
        if (order is null) return NotFound();

        if (order.Status is SalesOrderStatus.Fulfilled or SalesOrderStatus.Cancelled)
            return BadRequest($"Order is already {order.Status} and cannot be changed.");

        order.Status = dto.Status;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id}/fulfill")]
    [Authorize(Roles = "Admin,SalesExecutive,InventoryManager")]
    public async Task<IActionResult> Fulfill(int id, FulfillOrderDto dto)
    {
        var order = await _db.SalesOrders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();
        if (order.Status != SalesOrderStatus.Confirmed)
            return BadRequest("Only Confirmed orders can be fulfilled. Confirm the order first.");

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var stockItems = new Dictionary<int, StockItem>();
        foreach (var item in order.Items)
        {
            var stock = await _db.StockItems
                .FirstOrDefaultAsync(s => s.ProductId == item.ProductId && s.WarehouseId == dto.WarehouseId);

            if (stock is null || stock.Quantity < item.Quantity)
                return BadRequest($"Insufficient stock for product {item.ProductId} in the selected warehouse.");

            stockItems[item.ProductId] = stock;
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        foreach (var item in order.Items)
        {
            var stock = stockItems[item.ProductId];
            stock.Quantity -= item.Quantity;

            _db.StockMovements.Add(new StockMovement
            {
                ProductId = item.ProductId,
                WarehouseId = dto.WarehouseId,
                Type = StockMovementType.Out,
                Quantity = item.Quantity,
                Reference = order.OrderNumber,
                CreatedByUserId = userId
            });
        }

        order.Status = SalesOrderStatus.Fulfilled;
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Ok(new { order.Id, order.Status });
    }
}
