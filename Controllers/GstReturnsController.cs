using System.Text;
using ERP.Api.Data;
using ERP.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class GstReturnsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public GstReturnsController(ApplicationDbContext db) => _db = db;

    // Exports a GSTR-1-style CSV for the given period — B2B rows (customer has a GSTIN) and
    // B2C rows (no GSTIN) in the standard column layout most GST filing software / a CA can
    // import directly. This is generated purely from your own invoice data — it does not file
    // anything with the government; you still upload/file it yourself via the GST portal or your CA.
    [HttpGet("gstr1")]
    [Authorize(Roles = "Admin,Accountant")]
    public async Task<IActionResult> ExportGstr1([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        var fromUtc = DateTime.SpecifyKind(from.Date, DateTimeKind.Utc);
        var toUtc = DateTime.SpecifyKind(to.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);

        var invoices = await _db.Invoices
            .Include(i => i.SalesOrder).ThenInclude(o => o!.Customer)
            .Include(i => i.SalesOrder).ThenInclude(o => o!.Items).ThenInclude(item => item.Product)
            .Where(i => i.IssueDate >= fromUtc && i.IssueDate <= toUtc)
            .OrderBy(i => i.IssueDate)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("GSTIN/UIN of Recipient,Receiver Name,Invoice Number,Invoice Date,Invoice Value,Place of Supply,Reverse Charge,Invoice Type,Rate (%),Taxable Value,Integrated Tax,Central Tax,State/UT Tax,Invoice Category");

        foreach (var invoice in invoices)
        {
            var customer = invoice.SalesOrder!.Customer!;
            var category = string.IsNullOrWhiteSpace(customer.Gstin) ? "B2C" : "B2B";

            // Group this invoice's line items by tax rate, since GSTR-1 reports one row per rate slab
            var byRate = invoice.SalesOrder.Items.GroupBy(item => item.TaxRatePercent);

            foreach (var group in byRate)
            {
                var taxableValue = group.Sum(item => item.Quantity * item.UnitPrice);
                var rate = group.Key;
                var totalTaxForGroup = Math.Round(taxableValue * rate / 100m, 2);

                var isIntraState = invoice.CgstAmount > 0; // this invoice used CGST+SGST, so every rate group in it did too
                var igst = isIntraState ? 0 : totalTaxForGroup;
                var cgst = isIntraState ? Math.Round(totalTaxForGroup / 2m, 2) : 0;
                var sgst = isIntraState ? Math.Round(totalTaxForGroup / 2m, 2) : 0;

                sb.AppendLine(string.Join(",",
                    Csv(customer.Gstin ?? ""),
                    Csv(customer.Name),
                    Csv(invoice.InvoiceNumber),
                    invoice.IssueDate.ToString("dd-MM-yyyy"),
                    invoice.TotalAmount.ToString("F2"),
                    Csv(customer.State ?? ""),
                    "No",
                    "Regular",
                    rate.ToString("F1"),
                    taxableValue.ToString("F2"),
                    igst.ToString("F2"),
                    cgst.ToString("F2"),
                    sgst.ToString("F2"),
                    category));
            }
        }

        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
        return File(bytes, "text/csv", $"GSTR1_{from:yyyyMMdd}_{to:yyyyMMdd}.csv");
    }

    private static string Csv(string value) =>
        value.Contains(',') || value.Contains('"') ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
}
