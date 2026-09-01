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
public class CustomersController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public CustomersController(ApplicationDbContext db) => _db = db;

    private static CustomerDto ToDto(Customer c) => new(c.Id, c.Name, c.Email, c.Phone, c.Address, c.Gstin, c.State, c.CreditLimit);

    [HttpGet]
    public async Task<ActionResult<List<CustomerDto>>> GetAll([FromQuery] string? search)
    {
        var query = _db.Customers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.Name.Contains(search));

        var customers = await query.ToListAsync();
        return Ok(customers.Select(ToDto));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,SalesExecutive")]
    public async Task<ActionResult<CustomerDto>> Create(CreateCustomerDto dto)
    {
        var customer = new Customer
        {
            Name = dto.Name, Email = dto.Email, Phone = dto.Phone,
            Address = dto.Address, Gstin = dto.Gstin, State = dto.State, CreditLimit = dto.CreditLimit
        };
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        return Ok(ToDto(customer));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,SalesExecutive")]
    public async Task<IActionResult> Update(int id, CreateCustomerDto dto)
    {
        var customer = await _db.Customers.FindAsync(id);
        if (customer is null) return NotFound();

        customer.Name = dto.Name;
        customer.Email = dto.Email;
        customer.Phone = dto.Phone;
        customer.Address = dto.Address;
        customer.Gstin = dto.Gstin;
        customer.State = dto.State;
        customer.CreditLimit = dto.CreditLimit;

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin,SalesExecutive")]
    public async Task<IActionResult> Delete(int id)
    {
        var customer = await _db.Customers.FindAsync(id);
        if (customer is null) return NotFound();

        var hasHistory = await _db.Quotations.AnyAsync(q => q.CustomerId == id)
            || await _db.SalesOrders.AnyAsync(o => o.CustomerId == id);
        if (hasHistory) return Conflict("Cannot delete a customer with existing quotations or orders.");

        _db.Customers.Remove(customer);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
