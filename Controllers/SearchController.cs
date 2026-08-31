using ERP.Api.Data;
using ERP.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SearchController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public SearchController(ApplicationDbContext db) => _db = db;

    // Searches across Products, Employees, Customers, Quotations, Sales Orders, and Invoices.
    // Returns at most a handful of results per type so the dropdown stays fast and scannable.
    [HttpGet]
    public async Task<ActionResult<List<SearchResultDto>>> Search([FromQuery] string q)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Length < 2) return Ok(new List<SearchResultDto>());
        var term = q.ToLower();

        var results = new List<SearchResultDto>();

        var products = await _db.Products
            .Where(p => p.IsActive && (p.Name.ToLower().Contains(term) || p.Sku.ToLower().Contains(term)))
            .Take(5)
            .Select(p => new SearchResultDto("Product", p.Id.ToString(), p.Name, $"SKU: {p.Sku}", "/inventory"))
            .ToListAsync();
        results.AddRange(products);

        var employees = await _db.Employees
            .Include(e => e.User)
            .Where(e => e.IsActive && (e.User!.FullName.ToLower().Contains(term) || e.EmployeeCode.ToLower().Contains(term)))
            .Take(5)
            .Select(e => new SearchResultDto("Employee", e.Id.ToString(), e.User!.FullName, $"Code: {e.EmployeeCode}", "/hr"))
            .ToListAsync();
        results.AddRange(employees);

        var customers = await _db.Customers
            .Where(c => c.Name.ToLower().Contains(term))
            .Take(5)
            .Select(c => new SearchResultDto("Customer", c.Id.ToString(), c.Name, c.Email ?? "", "/sales"))
            .ToListAsync();
        results.AddRange(customers);

        var quotations = await _db.Quotations
            .Include(qt => qt.Customer)
            .Where(qt => qt.QuotationNumber.ToLower().Contains(term))
            .Take(5)
            .Select(qt => new SearchResultDto("Quotation", qt.Id.ToString(), qt.QuotationNumber, qt.Customer!.Name, "/sales"))
            .ToListAsync();
        results.AddRange(quotations);

        var orders = await _db.SalesOrders
            .Include(o => o.Customer)
            .Where(o => o.OrderNumber.ToLower().Contains(term))
            .Take(5)
            .Select(o => new SearchResultDto("Sales Order", o.Id.ToString(), o.OrderNumber, o.Customer!.Name, "/sales/orders"))
            .ToListAsync();
        results.AddRange(orders);

        var invoices = await _db.Invoices
            .Include(i => i.SalesOrder).ThenInclude(o => o!.Customer)
            .Where(i => i.InvoiceNumber.ToLower().Contains(term))
            .Take(5)
            .Select(i => new SearchResultDto("Invoice", i.Id.ToString(), i.InvoiceNumber, i.SalesOrder!.Customer!.Name, "/sales/invoices"))
            .ToListAsync();
        results.AddRange(invoices);

        return Ok(results);
    }
}
