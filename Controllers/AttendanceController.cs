using ERP.Api.Data;
using ERP.Api.DTOs.Hr;
using ERP.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AttendanceController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public AttendanceController(ApplicationDbContext db) => _db = db;

    private static DateTime DateOnly(DateTime dt) => DateTime.SpecifyKind(dt.Date, DateTimeKind.Utc);

    // GET /api/attendance?date=2026-08-10&employeeId=&departmentId=
    [HttpGet]
    public async Task<ActionResult<List<AttendanceDto>>> Get(
        [FromQuery] DateTime? date, [FromQuery] int? employeeId, [FromQuery] int? departmentId)
    {
        var query = _db.Attendances.Include(a => a.Employee!).ThenInclude(e => e.User).AsQueryable();

        if (date.HasValue) query = query.Where(a => a.Date == DateOnly(date.Value));
        if (employeeId.HasValue) query = query.Where(a => a.EmployeeId == employeeId.Value);
        if (departmentId.HasValue) query = query.Where(a => a.Employee!.DepartmentId == departmentId.Value);

        var records = await query.OrderByDescending(a => a.Date).ToListAsync();

        return Ok(records.Select(a => new AttendanceDto(
            a.Id, a.EmployeeId, a.Employee?.User?.FullName ?? "", a.Employee?.EmployeeCode ?? "",
            a.Date, a.CheckIn, a.CheckOut, a.Status, a.Notes)));
    }

    // Punch in for today. Creates today's record if it doesn't exist yet.
    [HttpPost("check-in")]
    public async Task<ActionResult<AttendanceDto>> CheckIn(CheckInDto dto)
    {
        var today = DateOnly(DateTime.UtcNow);
        var record = await _db.Attendances
            .FirstOrDefaultAsync(a => a.EmployeeId == dto.EmployeeId && a.Date == today);

        if (record is not null)
            return Conflict("Already checked in today.");

        record = new Attendance
        {
            EmployeeId = dto.EmployeeId,
            Date = today,
            CheckIn = DateTime.UtcNow,
            Status = AttendanceStatus.Present
        };
        _db.Attendances.Add(record);
        await _db.SaveChangesAsync();

        return Ok(new AttendanceDto(record.Id, record.EmployeeId, "", "", record.Date, record.CheckIn, record.CheckOut, record.Status, record.Notes));
    }

    [HttpPost("check-out")]
    public async Task<ActionResult<AttendanceDto>> CheckOut(CheckOutDto dto)
    {
        var today = DateOnly(DateTime.UtcNow);
        var record = await _db.Attendances
            .FirstOrDefaultAsync(a => a.EmployeeId == dto.EmployeeId && a.Date == today);

        if (record is null) return NotFound("No check-in found for today.");
        if (record.CheckOut is not null) return Conflict("Already checked out today.");

        record.CheckOut = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok(new AttendanceDto(record.Id, record.EmployeeId, "", "", record.Date, record.CheckIn, record.CheckOut, record.Status, record.Notes));
    }

    // Manual entry for Absent / OnLeave / HalfDay / backdated corrections — HR/Admin only
    [HttpPost("mark")]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<IActionResult> Mark(MarkAttendanceDto dto)
    {
        var date = DateOnly(dto.Date);
        var record = await _db.Attendances
            .FirstOrDefaultAsync(a => a.EmployeeId == dto.EmployeeId && a.Date == date);

        if (record is null)
        {
            record = new Attendance { EmployeeId = dto.EmployeeId, Date = date };
            _db.Attendances.Add(record);
        }

        record.Status = dto.Status;
        record.Notes = dto.Notes;
        await _db.SaveChangesAsync();

        return Ok(new AttendanceDto(record.Id, record.EmployeeId, "", "", record.Date, record.CheckIn, record.CheckOut, record.Status, record.Notes));
    }

    // Monthly summary per employee — present/absent/leave day counts, used for payroll input later
    [HttpGet("summary")]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<IActionResult> MonthlySummary([FromQuery] int year, [FromQuery] int month)
    {
        var records = await _db.Attendances
            .Include(a => a.Employee!).ThenInclude(e => e.User)
            .Where(a => a.Date.Year == year && a.Date.Month == month)
            .ToListAsync();

        var summary = records
            .GroupBy(a => new { a.EmployeeId, Name = a.Employee?.User?.FullName ?? "", Code = a.Employee?.EmployeeCode ?? "" })
            .Select(g => new
            {
                g.Key.EmployeeId,
                g.Key.Name,
                g.Key.Code,
                Present = g.Count(a => a.Status == AttendanceStatus.Present),
                Absent = g.Count(a => a.Status == AttendanceStatus.Absent),
                HalfDay = g.Count(a => a.Status == AttendanceStatus.HalfDay),
                OnLeave = g.Count(a => a.Status == AttendanceStatus.OnLeave)
            });

        return Ok(summary);
    }
}
