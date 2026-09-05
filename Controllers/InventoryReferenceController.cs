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
public class CategoriesController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public CategoriesController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<CategoryDto>>> GetAll() =>
        await _db.Categories.Select(c => new CategoryDto(c.Id, c.Name, c.Description)).ToListAsync();

    [HttpPost]
    [Authorize(Roles = "Admin,InventoryManager")]
    public async Task<ActionResult<CategoryDto>> Create(CreateCategoryDto dto)
    {
        var category = new Category { Name = dto.Name, Description = dto.Description };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        return Ok(new CategoryDto(category.Id, category.Name, category.Description));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,InventoryManager")]
    public async Task<IActionResult> Update(int id, CreateCategoryDto dto)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category is null) return NotFound();
        category.Name = dto.Name;
        category.Description = dto.Description;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin,InventoryManager")]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category is null) return NotFound();
        if (await _db.Products.AnyAsync(p => p.CategoryId == id))
            return Conflict("Cannot delete a category that has products assigned to it.");
        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SuppliersController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public SuppliersController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<SupplierDto>>> GetAll() =>
        await _db.Suppliers
            .Select(s => new SupplierDto(s.Id, s.Name, s.ContactEmail, s.Phone, s.Address, s.Gstin, s.State))
            .ToListAsync();

    [HttpPost]
    [Authorize(Roles = "Admin,InventoryManager")]
    public async Task<ActionResult<SupplierDto>> Create(CreateSupplierDto dto)
    {
        var supplier = new Supplier
        {
            Name = dto.Name,
            ContactEmail = dto.ContactEmail,
            Phone = dto.Phone,
            Address = dto.Address,
            Gstin = dto.Gstin,
            State = dto.State
        };
        _db.Suppliers.Add(supplier);
        await _db.SaveChangesAsync();
        return Ok(new SupplierDto(supplier.Id, supplier.Name, supplier.ContactEmail, supplier.Phone, supplier.Address, supplier.Gstin, supplier.State));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,InventoryManager")]
    public async Task<IActionResult> Update(int id, CreateSupplierDto dto)
    {
        var supplier = await _db.Suppliers.FindAsync(id);
        if (supplier is null) return NotFound();

        supplier.Name = dto.Name;
        supplier.ContactEmail = dto.ContactEmail;
        supplier.Phone = dto.Phone;
        supplier.Address = dto.Address;
        supplier.Gstin = dto.Gstin;
        supplier.State = dto.State;

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin,InventoryManager")]
    public async Task<IActionResult> Delete(int id)
    {
        var supplier = await _db.Suppliers.FindAsync(id);
        if (supplier is null) return NotFound();
        if (await _db.Products.AnyAsync(p => p.SupplierId == id))
            return Conflict("Cannot delete a supplier that has products assigned to it.");
        _db.Suppliers.Remove(supplier);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class WarehousesController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public WarehousesController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<WarehouseDto>>> GetAll() =>
        await _db.Warehouses.Select(w => new WarehouseDto(w.Id, w.Name, w.Location)).ToListAsync();

    [HttpPost]
    [Authorize(Roles = "Admin,InventoryManager")]
    public async Task<ActionResult<WarehouseDto>> Create(CreateWarehouseDto dto)
    {
        var warehouse = new Warehouse { Name = dto.Name, Location = dto.Location };
        _db.Warehouses.Add(warehouse);
        await _db.SaveChangesAsync();
        return Ok(new WarehouseDto(warehouse.Id, warehouse.Name, warehouse.Location));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,InventoryManager")]
    public async Task<IActionResult> Update(int id, CreateWarehouseDto dto)
    {
        var warehouse = await _db.Warehouses.FindAsync(id);
        if (warehouse is null) return NotFound();
        warehouse.Name = dto.Name;
        warehouse.Location = dto.Location;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin,InventoryManager")]
    public async Task<IActionResult> Delete(int id)
    {
        var warehouse = await _db.Warehouses.FindAsync(id);
        if (warehouse is null) return NotFound();
        if (await _db.StockItems.AnyAsync(s => s.WarehouseId == id && s.Quantity > 0))
            return Conflict("Cannot delete a warehouse that still holds stock.");
        _db.Warehouses.Remove(warehouse);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
