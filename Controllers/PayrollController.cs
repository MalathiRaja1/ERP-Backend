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
    private readonly IEmailService _email;
    public PayrollController(ApplicationDbContext db, ILedgerService ledger, IEmailService email)
    {
        _db = db;
        _ledger = ledger;
        _email = email;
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
        return Ok(runs.Select(r => ToDto(r, 0)));
    }

    [HttpPost("generate")]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<ActionResult<PayrollRunDto>> Generate(GeneratePayrollDto dto)
    {
        var employee = await _db.Employees.Include(e => e.User).FirstOrDefaultAsync(e => e.Id == dto.EmployeeId);
        if (employee is null) return NotFound("Employee not found.");

        var periodStart = DateTime.SpecifyKind(dto.PeriodStart.Date, DateTimeKind.Utc);
        var periodEnd = DateTime.SpecifyKind(dto.PeriodEnd.Date, DateTimeKind.Utc);

        var alreadyExists = await _db.PayrollRuns.AnyAsync(p =>
            p.EmployeeId == dto.EmployeeId && p.PeriodStart == periodStart && p.PeriodEnd == periodEnd);
        if (alreadyExists) return Conflict("A payroll run already exists for this employee and period.");

        var absentDays = await _db.Attendances.CountAsync(a =>
            a.EmployeeId == dto.EmployeeId &&
            a.Date >= periodStart && a.Date <= periodEnd &&
            a.Status == AttendanceStatus.Absent);

        var dailyRate = employee.Salary / 30m;
        var attendanceDeduction = dailyRate * absentDays;
        var totalDeductions = attendanceDeduction + dto.AdditionalDeductions;
        var netPay = employee.Salary - totalDeductions;

        var run = new PayrollRun
        {
            EmployeeId = dto.EmployeeId,
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
            GrossPay = employee.Salary,
            Deductions = totalDeductions,
            NetPay = netPay
        };
        _db.PayrollRuns.Add(run);
        await _db.SaveChangesAsync();

        return Ok(ToDto(run, absentDays) with { EmployeeName = employee.User?.FullName ?? "", EmployeeCode = employee.EmployeeCode });
    }

    // Marks a run as paid, posts Debit Salary Expense / Credit Bank, and emails the employee a payslip summary.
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

        if (run.Employee?.User?.Email is not null)
        {
            var html = $@"
                <h2>Payslip</h2>
                <p>Hi {run.Employee.User.FullName},</p>
                <p>Your salary for the period <b>{run.PeriodStart:d}</b> to <b>{run.PeriodEnd:d}</b> has been paid.</p>
                <table border='1' cellpadding='6' style='border-collapse:collapse'>
                    <tr><td>Gross Pay</td><td>₹{run.GrossPay:F2}</td></tr>
                    <tr><td>Deductions</td><td>₹{run.Deductions:F2}</td></tr>
                    <tr><td><b>Net Pay</b></td><td><b>₹{run.NetPay:F2}</b></td></tr>
                </table>";
            await _email.SendAsync(run.Employee.User.Email, run.Employee.User.FullName, "Your Payslip", html);
        }

        return Ok(new { run.Id, run.PaidOn, Warning = warning });
    }
}
