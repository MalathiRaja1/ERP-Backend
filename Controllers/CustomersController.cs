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

    [HttpGet]
    public async Task<ActionResult<List<CustomerDto>>> GetAll([FromQuery] string? search)
    {
        var query = _db.Customers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.Name.Contains(search));

        return Ok(await query
            .Select(c => new CustomerDto(c.Id, c.Name, c.Email, c.Phone, c.Address, c.CreditLimit))
            .ToListAsync());
    }

    [HttpPost]
    [Authorize(Roles = "Admin,SalesExecutive")]
    public async Task<ActionResult<CustomerDto>> Create(CreateCustomerDto dto)
    {
        var customer = new Customer
        {
            Name = dto.Name, Email = dto.Email, Phone = dto.Phone,
            Address = dto.Address, CreditLimit = dto.CreditLimit
        };
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        return Ok(new CustomerDto(customer.Id, customer.Name, customer.Email, customer.Phone, customer.Address, customer.CreditLimit));
    }
}
