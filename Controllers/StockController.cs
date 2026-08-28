using System.Security.Claims;
using ERP.Api.Data;
using ERP.Api.DTOs.Inventory;
using ERP.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class StockController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public StockController(ApplicationDbContext db) => _db = db;

    [HttpGet("levels")]
    public async Task<ActionResult<List<StockLevelDto>>> GetLevels([FromQuery] int? warehouseId)
    {
        var query = _db.StockItems.Include(s => s.Product).Include(s => s.Warehouse).AsQueryable();
        if (warehouseId.HasValue) query = query.Where(s => s.WarehouseId == warehouseId.Value);

        var levels = await query
            .Select(s => new StockLevelDto(
                s.ProductId, s.Product!.Name, s.WarehouseId, s.Warehouse!.Name, s.Quantity))
            .ToListAsync();

        return Ok(levels);
    }

    // Records a movement and atomically adjusts the StockItem quantity.
    // In/Adjustment(+) increases stock; Out/Transfer decreases it (validated against available quantity).
    [HttpPost("movements")]
    [Authorize(Roles = "Admin,InventoryManager")]
    public async Task<IActionResult> RecordMovement(StockMovementRequestDto dto)
    {
        if (dto.Quantity <= 0) return BadRequest("Quantity must be positive.");

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var stockItem = await _db.StockItems
            .FirstOrDefaultAsync(s => s.ProductId == dto.ProductId && s.WarehouseId == dto.WarehouseId);

        if (stockItem is null)
        {
            stockItem = new StockItem { ProductId = dto.ProductId, WarehouseId = dto.WarehouseId, Quantity = 0 };
            _db.StockItems.Add(stockItem);
        }

        var isInbound = dto.Type is StockMovementType.In or StockMovementType.Adjustment;

        if (!isInbound && stockItem.Quantity < dto.Quantity)
            return BadRequest($"Insufficient stock. Available: {stockItem.Quantity}, requested: {dto.Quantity}.");

        stockItem.Quantity += isInbound ? dto.Quantity : -dto.Quantity;

        _db.StockMovements.Add(new StockMovement
        {
            ProductId = dto.ProductId,
            WarehouseId = dto.WarehouseId,
            Type = dto.Type,
            Quantity = dto.Quantity,
            Reference = dto.Reference,
            CreatedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)
        });

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Ok(new { stockItem.ProductId, stockItem.WarehouseId, NewQuantity = stockItem.Quantity });
    }

    [HttpGet("movements")]
    public async Task<IActionResult> GetMovements([FromQuery] int? productId, [FromQuery] int take = 50)
    {
        var query = _db.StockMovements.Include(m => m.Product).Include(m => m.Warehouse).AsQueryable();
        if (productId.HasValue) query = query.Where(m => m.ProductId == productId.Value);

        var movements = await query
            .OrderByDescending(m => m.Timestamp)
            .Take(take)
            .Select(m => new
            {
                m.Id, ProductName = m.Product!.Name, WarehouseName = m.Warehouse!.Name,
                m.Type, m.Quantity, m.Reference, m.Timestamp
            })
            .ToListAsync();

        return Ok(movements);
    }
}
