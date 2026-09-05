using ERP.Api.Data;
using ERP.Api.DTOs.Purchasing;
using ERP.Api.Entities;
using ERP.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SupplierBillsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly ILedgerService _ledger;
    private readonly IDocumentNumberingService _numbering;
    public SupplierBillsController(ApplicationDbContext db, ILedgerService ledger, IDocumentNumberingService numbering)
    {
        _db = db;
        _ledger = ledger;
        _numbering = numbering;
    }

    private static SupplierBillDto ToDto(SupplierBill b)
    {
        var paid = b.Payments.Sum(p => p.Amount);
        return new SupplierBillDto(
            b.Id, b.BillNumber, b.PurchaseOrderId, b.PurchaseOrder?.PoNumber ?? "",
            b.PurchaseOrder?.Supplier?.Name ?? "", b.BillDate, b.DueDate, b.Status,
            b.Subtotal, b.CgstAmount, b.SgstAmount, b.IgstAmount, b.TotalAmount,
            paid, b.TotalAmount - paid);
    }

    [HttpGet]
    public async Task<ActionResult<List<SupplierBillDto>>> GetAll([FromQuery] SupplierBillStatus? status)
    {
        var query = _db.SupplierBills
            .Include(b => b.PurchaseOrder).ThenInclude(po => po!.Supplier)
            .Include(b => b.Payments)
            .AsQueryable();

        if (status.HasValue) query = query.Where(b => b.Status == status.Value);

        var bills = await query.OrderByDescending(b => b.BillDate).ToListAsync();
        return Ok(bills.Select(ToDto));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<SupplierBillDto>> GetById(int id)
    {
        var bill = await _db.SupplierBills
            .Include(b => b.PurchaseOrder).ThenInclude(po => po!.Supplier)
            .Include(b => b.Payments)
            .FirstOrDefaultAsync(b => b.Id == id);
        return bill is null ? NotFound() : Ok(ToDto(bill));
    }

    // Generates a bill from a Received purchase order — carries over its GST breakdown and
    // posts Debit Purchase Expense / Credit Accounts Payable.
    [HttpPost]
    [Authorize(Roles = "Admin,Accountant,InventoryManager")]
    public async Task<ActionResult<SupplierBillDto>> Create(CreateSupplierBillDto dto)
    {
        var po = await _db.PurchaseOrders.Include(x => x.Bill).FirstOrDefaultAsync(x => x.Id == dto.PurchaseOrderId);
        if (po is null) return NotFound("Purchase order not found.");
        if (po.Status != PurchaseOrderStatus.Received) return BadRequest("Only Received purchase orders can be billed.");
        if (po.Bill is not null) return Conflict("This purchase order already has a bill.");

        var billNumber = await _numbering.GetNextNumberAsync(DocumentType.SupplierBill);

        var bill = new SupplierBill
        {
            BillNumber = billNumber,
            PurchaseOrderId = po.Id,
            DueDate = DateTime.SpecifyKind(dto.DueDate, DateTimeKind.Utc),
            Subtotal = po.Subtotal,
            CgstAmount = po.CgstAmount,
            SgstAmount = po.SgstAmount,
            IgstAmount = po.IgstAmount,
            TotalAmount = po.TotalAmount
        };
        _db.SupplierBills.Add(bill);
        await _db.SaveChangesAsync();

        try
        {
            await _ledger.PostEntryAsync(
                StandardAccounts.PurchaseExpense, StandardAccounts.AccountsPayable,
                bill.TotalAmount, $"Supplier Bill {bill.BillNumber}", "SupplierBill", bill.Id);
        }
        catch (InvalidOperationException ex)
        {
            return Ok(new
            {
                Bill = ToDto(await _db.SupplierBills.Include(b => b.PurchaseOrder).ThenInclude(p => p!.Supplier).Include(b => b.Payments).FirstAsync(b => b.Id == bill.Id)),
                Warning = $"Bill created, but ledger posting failed: {ex.Message}"
            });
        }

        var saved = await _db.SupplierBills
            .Include(b => b.PurchaseOrder).ThenInclude(p => p!.Supplier).Include(b => b.Payments)
            .FirstAsync(b => b.Id == bill.Id);

        return CreatedAtAction(nameof(GetById), new { id = saved.Id }, ToDto(saved));
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SupplierPaymentsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly ILedgerService _ledger;
    public SupplierPaymentsController(ApplicationDbContext db, ILedgerService ledger)
    {
        _db = db;
        _ledger = ledger;
    }

    // Records a payment TO a supplier and posts Debit Accounts Payable / Credit Cash or Bank —
    // the mirror of the Sales-side Payments controller.
    [HttpPost]
    [Authorize(Roles = "Admin,Accountant")]
    public async Task<IActionResult> Record(RecordSupplierPaymentDto dto)
    {
        var bill = await _db.SupplierBills.Include(b => b.Payments).FirstOrDefaultAsync(b => b.Id == dto.SupplierBillId);
        if (bill is null) return NotFound("Supplier bill not found.");
        if (dto.Amount <= 0) return BadRequest("Payment amount must be positive.");

        var alreadyPaid = bill.Payments.Sum(p => p.Amount);
        var due = bill.TotalAmount - alreadyPaid;
        if (dto.Amount > due) return BadRequest($"Payment exceeds amount due ({due:C}).");

        var payment = new SupplierPayment
        {
            SupplierBillId = dto.SupplierBillId,
            Amount = dto.Amount,
            Method = dto.Method,
            Reference = dto.Reference
        };
        _db.SupplierPayments.Add(payment);

        var newPaidTotal = alreadyPaid + dto.Amount;
        bill.Status = newPaidTotal >= bill.TotalAmount ? SupplierBillStatus.Paid : SupplierBillStatus.PartiallyPaid;

        await _db.SaveChangesAsync();

        var creditCode = dto.Method == PaymentMethod.Cash ? StandardAccounts.Cash : StandardAccounts.Bank;
        string? warning = null;
        try
        {
            await _ledger.PostEntryAsync(
                StandardAccounts.AccountsPayable, creditCode,
                dto.Amount, $"Payment for bill {bill.BillNumber}", "SupplierPayment", payment.Id);
        }
        catch (InvalidOperationException ex)
        {
            warning = $"Payment recorded, but ledger posting failed: {ex.Message}";
        }

        return Ok(new { bill.Id, bill.Status, AmountDue = bill.TotalAmount - newPaidTotal, Warning = warning });
    }
}
