using ERP.Api.Data;
using ERP.Api.DTOs.Hr;
using ERP.Api.Entities;
using ERP.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PayrollController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly ILedgerService _ledger;
    public PayrollController(ApplicationDbContext db, ILedgerService ledger)
    {
        _db = db;
        _ledger = ledger;
    }

    private static PayrollRunDto ToDto(PayrollRun p, int absentDays) => new(
        p.Id, p.EmployeeId, p.Employee?.User?.FullName ?? "", p.Employee?.EmployeeCode ?? "",
        p.PeriodStart, p.PeriodEnd, p.GrossPay, p.Deductions, p.NetPay, absentDays, p.PaidOn);

    [HttpGet]
    [Authorize(Roles = "Admin,HRManager,Accountant")]
    public async Task<ActionResult<List<PayrollRunDto>>> GetAll([FromQuery] int? employeeId)
    {
        var query = _db.PayrollRuns.Include(p => p.Employee!).ThenInclude(e => e.User).AsQueryable();
        if (employeeId.HasValue) query = query.Where(p => p.EmployeeId == employeeId.Value);

        var runs = await query.OrderByDescending(p => p.PeriodStart).ToListAsync();
        return Ok(runs.Select(r => ToDto(r, 0))); // absent-day count only recomputed at generation time
    }

    // Generates a payroll run for one employee/period. Gross pay = employee's monthly salary.
    // Deductions = (salary / 30 * Absent days in that period) + any manual AdditionalDeductions entered.
    [HttpPost("generate")]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<ActionResult<PayrollRunDto>> Generate(GeneratePayrollDto dto)
    {
        var employee = await _db.Employees.Include(e => e.User).FirstOrDefaultAsync(e => e.Id == dto.EmployeeId);
        if (employee is null) return NotFound("Employee not found.");

        var alreadyExists = await _db.PayrollRuns.AnyAsync(p =>
        p.EmployeeId == dto.EmployeeId &&
        p.PeriodStart == DateTime.SpecifyKind(dto.PeriodStart.Date, DateTimeKind.Utc) &&
        p.PeriodEnd == DateTime.SpecifyKind(dto.PeriodEnd.Date, DateTimeKind.Utc));
        if (alreadyExists) return Conflict("A payroll run already exists for this employee and period.");

        var absentDays = await _db.Attendances.CountAsync(a =>
            a.EmployeeId == dto.EmployeeId &&
            a.Date >= dto.PeriodStart.Date && a.Date <= dto.PeriodEnd.Date &&
            a.Status == AttendanceStatus.Absent);

        var dailyRate = employee.Salary / 30m;
        var attendanceDeduction = dailyRate * absentDays;
        var totalDeductions = attendanceDeduction + dto.AdditionalDeductions;
        var netPay = employee.Salary - totalDeductions;

        var run = new PayrollRun
        {
            EmployeeId = dto.EmployeeId,
            PeriodStart = DateTime.SpecifyKind(dto.PeriodStart.Date, DateTimeKind.Utc),
            PeriodEnd = DateTime.SpecifyKind(dto.PeriodEnd.Date, DateTimeKind.Utc),
            GrossPay = employee.Salary,
            Deductions = totalDeductions,
            NetPay = netPay
        };
        _db.PayrollRuns.Add(run);
        await _db.SaveChangesAsync();

        return Ok(ToDto(run, absentDays) with { EmployeeName = employee.User?.FullName ?? "", EmployeeCode = employee.EmployeeCode });
    }

    // Marks a run as paid and posts Debit Salary Expense / Credit Bank for the net pay amount.
    [HttpPost("{id}/mark-paid")]
    [Authorize(Roles = "Admin,HRManager,Accountant")]
    public async Task<IActionResult> MarkPaid(int id)
    {
        var run = await _db.PayrollRuns.Include(p => p.Employee!).ThenInclude(e => e.User).FirstOrDefaultAsync(p => p.Id == id);
        if (run is null) return NotFound();
        if (run.PaidOn is not null) return Conflict("This payroll run is already marked paid.");

        run.PaidOn = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        string? warning = null;
        try
        {
            await _ledger.PostEntryAsync(
                StandardAccounts.SalaryExpense, StandardAccounts.Bank,
                run.NetPay, $"Payroll {run.PeriodStart:MMM yyyy} — {run.Employee?.EmployeeCode}", "Payroll", run.Id);
        }
        catch (InvalidOperationException ex)
        {
            warning = $"Marked paid, but ledger posting failed: {ex.Message}";
        }

        return Ok(new { run.Id, run.PaidOn, Warning = warning });
    }
}
