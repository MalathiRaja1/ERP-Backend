using ERP.Api.Data;
using ERP.Api.DTOs.Notifications;
using ERP.Api.Entities;
using ERP.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IEmailService _email;
    private readonly UserManager<ApplicationUser> _userManager;

    public NotificationsController(ApplicationDbContext db, IEmailService email, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _email = email;
        _userManager = userManager;
    }

    private async Task<List<ApplicationUser>> GetRecipientsAsync(params string[] roles)
    {
        var recipients = new List<ApplicationUser>();
        foreach (var role in roles)
        {
            var users = await _userManager.GetUsersInRoleAsync(role);
            recipients.AddRange(users.Where(u => u.IsActive && !string.IsNullOrEmpty(u.Email)));
        }
        return recipients.DistinctBy(u => u.Email).ToList();
    }

    // Sends a low-stock digest to Admin + InventoryManager. Trigger manually from the Dashboard
    // ("Send Low Stock Alert" button) rather than on a schedule, since the free hosting tier
    // sleeps when idle and can't reliably run background timers.
    [HttpPost("send-low-stock-alert")]
    [Authorize(Roles = "Admin,InventoryManager")]
    public async Task<ActionResult<SendAlertResultDto>> SendLowStockAlert()
    {
        var products = await _db.Products
            .Include(p => p.StockItems)
            .Where(p => p.IsActive)
            .ToListAsync();

        var lowStock = products
            .Select(p => new { p.Sku, p.Name, Total = p.StockItems.Sum(s => s.Quantity), p.ReorderLevel })
            .Where(p => p.Total <= p.ReorderLevel)
            .ToList();

        if (lowStock.Count == 0)
            return Ok(new SendAlertResultDto(0, "No low-stock items right now — nothing sent."));

        var rows = string.Join("", lowStock.Select(p =>
            $"<tr><td>{p.Sku}</td><td>{p.Name}</td><td>{p.Total}</td><td>{p.ReorderLevel}</td></tr>"));

        var html = $@"
            <h2>Low Stock Alert</h2>
            <p>{lowStock.Count} product(s) are at or below their reorder level:</p>
            <table border='1' cellpadding='6' style='border-collapse:collapse'>
                <tr><th>SKU</th><th>Product</th><th>Stock</th><th>Reorder Level</th></tr>
                {rows}
            </table>";

        var recipients = await GetRecipientsAsync("Admin", "InventoryManager");
        foreach (var user in recipients)
            await _email.SendAsync(user.Email!, user.FullName, $"Low Stock Alert — {lowStock.Count} item(s)", html);

        return Ok(new SendAlertResultDto(recipients.Count, $"Sent low-stock alert for {lowStock.Count} item(s) to {recipients.Count} recipient(s)."));
    }

    // Sends an overdue-invoice digest to Admin + Accountant. Same manual-trigger reasoning as above.
    [HttpPost("send-overdue-invoices-alert")]
    [Authorize(Roles = "Admin,Accountant")]
    public async Task<ActionResult<SendAlertResultDto>> SendOverdueInvoicesAlert()
    {
        var today = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);

        var overdue = await _db.Invoices
            .Include(i => i.SalesOrder).ThenInclude(o => o!.Customer)
            .Include(i => i.Payments)
            .Where(i => i.Status != InvoiceStatus.Paid && i.DueDate < today)
            .ToListAsync();

        if (overdue.Count == 0)
            return Ok(new SendAlertResultDto(0, "No overdue invoices right now — nothing sent."));

        var rows = string.Join("", overdue.Select(i =>
        {
            var due = i.TotalAmount - i.Payments.Sum(p => p.Amount);
            return $"<tr><td>{i.InvoiceNumber}</td><td>{i.SalesOrder?.Customer?.Name}</td><td>{i.DueDate:d}</td><td>₹{due:F2}</td></tr>";
        }));

        var html = $@"
            <h2>Overdue Invoices</h2>
            <p>{overdue.Count} invoice(s) are past their due date:</p>
            <table border='1' cellpadding='6' style='border-collapse:collapse'>
                <tr><th>Invoice #</th><th>Customer</th><th>Due Date</th><th>Amount Due</th></tr>
                {rows}
            </table>";

        var recipients = await GetRecipientsAsync("Admin", "Accountant");
        foreach (var user in recipients)
            await _email.SendAsync(user.Email!, user.FullName, $"Overdue Invoices — {overdue.Count} invoice(s)", html);

        return Ok(new SendAlertResultDto(recipients.Count, $"Sent overdue-invoice alert for {overdue.Count} invoice(s) to {recipients.Count} recipient(s)."));
    }
}
