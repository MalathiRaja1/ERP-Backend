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
public class ProductsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public ProductsController(ApplicationDbContext db) => _db = db;

    // GET /api/products?search=&categoryId=&lowStockOnly=false
    [HttpGet]
    public async Task<ActionResult<List<ProductDto>>> GetAll(
        [FromQuery] string? search, [FromQuery] int? categoryId, [FromQuery] bool lowStockOnly = false)
    {
        var query = _db.Products
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .Include(p => p.StockItems)
            .Where(p => p.IsActive)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search) || p.Sku.Contains(search));

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        var products = await query.ToListAsync();

        var result = products.Select(p => new ProductDto(
            p.Id, p.Sku, p.Name, p.Description,
            p.CategoryId, p.Category?.Name ?? "",
            p.SupplierId, p.Supplier?.Name ?? "",
            p.UnitPrice, p.ReorderLevel, p.IsActive,
            p.StockItems.Sum(s => s.Quantity)
        ));

        if (lowStockOnly)
            result = result.Where(p => p.TotalStock <= p.ReorderLevel);

        return Ok(result.ToList());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ProductDto>> GetById(int id)
    {
        var p = await _db.Products
            .Include(x => x.Category).Include(x => x.Supplier).Include(x => x.StockItems)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (p is null) return NotFound();

        return Ok(new ProductDto(
            p.Id, p.Sku, p.Name, p.Description,
            p.CategoryId, p.Category?.Name ?? "",
            p.SupplierId, p.Supplier?.Name ?? "",
            p.UnitPrice, p.ReorderLevel, p.IsActive,
            p.StockItems.Sum(s => s.Quantity)));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,InventoryManager")]
    public async Task<ActionResult<ProductDto>> Create(CreateProductDto dto)
    {
        if (await _db.Products.AnyAsync(p => p.Sku == dto.Sku))
            return Conflict($"SKU '{dto.Sku}' already exists.");

        var product = new Product
        {
            Sku = dto.Sku, Name = dto.Name, Description = dto.Description,
            CategoryId = dto.CategoryId, SupplierId = dto.SupplierId,
            UnitPrice = dto.UnitPrice, ReorderLevel = dto.ReorderLevel
        };
        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = product.Id },
            new ProductDto(product.Id, product.Sku, product.Name, product.Description,
                product.CategoryId, "", product.SupplierId, "", product.UnitPrice, product.ReorderLevel, true, 0));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,InventoryManager")]
    public async Task<IActionResult> Update(int id, CreateProductDto dto)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound();

        product.Name = dto.Name;
        product.Description = dto.Description;
        product.CategoryId = dto.CategoryId;
        product.SupplierId = dto.SupplierId;
        product.UnitPrice = dto.UnitPrice;
        product.ReorderLevel = dto.ReorderLevel;

        await _db.SaveChangesAsync();
        return NoContent();
    }

    // Soft delete — keeps history for past sales orders / stock movements intact
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin,InventoryManager")]
    public async Task<IActionResult> Deactivate(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound();
        product.IsActive = false;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
