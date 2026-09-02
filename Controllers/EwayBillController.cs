using ERP.Api.Data;
using ERP.Api.DTOs.Gst;
using ERP.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EwayBillController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public EwayBillController(ApplicationDbContext db) => _db = db;

    private static EwayBillDto ToDto(EwayBill e) => new(
        e.Id, e.InvoiceId, e.EwayBillNumber, e.TransporterName, e.TransporterGstin,
        e.VehicleNumber, e.DistanceKm, e.GeneratedDate, e.ValidUntil);

    [HttpGet("invoice/{invoiceId}")]
    public async Task<ActionResult<EwayBillDto>> GetForInvoice(int invoiceId)
    {
        var ewayBill = await _db.EwayBills.FirstOrDefaultAsync(e => e.InvoiceId == invoiceId);
        return ewayBill is null ? NotFound() : Ok(ToDto(ewayBill));
    }

    // Records e-way bill details you generated externally (government e-way bill portal or your GSP).
    // One invoice can have at most one e-way bill on file at a time; re-recording overwrites it.
    [HttpPost("invoice/{invoiceId}")]
    [Authorize(Roles = "Admin,Accountant,SalesExecutive")]
    public async Task<ActionResult<EwayBillDto>> Record(int invoiceId, RecordEwayBillDto dto)
    {
        var invoiceExists = await _db.Invoices.AnyAsync(i => i.Id == invoiceId);
        if (!invoiceExists) return NotFound("Invoice not found.");

        var existing = await _db.EwayBills.FirstOrDefaultAsync(e => e.InvoiceId == invoiceId);
        if (existing is null)
        {
            existing = new EwayBill { InvoiceId = invoiceId };
            _db.EwayBills.Add(existing);
        }

        existing.EwayBillNumber = dto.EwayBillNumber;
        existing.TransporterName = dto.TransporterName;
        existing.TransporterGstin = dto.TransporterGstin;
        existing.VehicleNumber = dto.VehicleNumber;
        existing.DistanceKm = dto.DistanceKm;
        existing.GeneratedDate = DateTime.SpecifyKind(dto.GeneratedDate, DateTimeKind.Utc);
        existing.ValidUntil = dto.ValidUntil.HasValue ? DateTime.SpecifyKind(dto.ValidUntil.Value, DateTimeKind.Utc) : null;

        await _db.SaveChangesAsync();
        return Ok(ToDto(existing));
    }
}
