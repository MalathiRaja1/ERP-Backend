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
public class LeaveRequestsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public LeaveRequestsController(ApplicationDbContext db) => _db = db;

    private static LeaveRequestDto ToDto(LeaveRequest l) => new(
        l.Id, l.EmployeeId, l.Employee?.User?.FullName ?? "", l.Employee?.EmployeeCode ?? "",
        l.StartDate, l.EndDate, l.Type, l.Status, l.Reason);

    [HttpGet]
    public async Task<ActionResult<List<LeaveRequestDto>>> GetAll(
        [FromQuery] int? employeeId, [FromQuery] LeaveStatus? status)
    {
        var query = _db.LeaveRequests.Include(l => l.Employee!).ThenInclude(e => e.User).AsQueryable();
        if (employeeId.HasValue) query = query.Where(l => l.EmployeeId == employeeId.Value);
        if (status.HasValue) query = query.Where(l => l.Status == status.Value);

        var requests = await query.OrderByDescending(l => l.StartDate).ToListAsync();
        return Ok(requests.Select(ToDto));
    }

    // Any authenticated employee can submit a leave request for themselves (or HR/Admin on their behalf)
    [HttpPost]
    public async Task<ActionResult<LeaveRequestDto>> Create(CreateLeaveRequestDto dto)
    {
        if (dto.EndDate < dto.StartDate) return BadRequest("End date cannot be before start date.");

        var employeeExists = await _db.Employees.AnyAsync(e => e.Id == dto.EmployeeId);
        if (!employeeExists) return NotFound("Employee not found.");

        var leave = new LeaveRequest
        {
            EmployeeId = dto.EmployeeId,
            StartDate = DateTime.SpecifyKind(dto.StartDate, DateTimeKind.Utc),
            EndDate = DateTime.SpecifyKind(dto.EndDate, DateTimeKind.Utc),
            Type = dto.Type,
            Reason = dto.Reason
        };
        _db.LeaveRequests.Add(leave);
        await _db.SaveChangesAsync();

        var saved = await _db.LeaveRequests.Include(l => l.Employee!).ThenInclude(e => e.User).FirstAsync(l => l.Id == leave.Id);
        return CreatedAtAction(nameof(GetAll), new { }, ToDto(saved));
    }

    // Approving marks matching attendance days as OnLeave so payroll deductions stay consistent
    [HttpPatch("{id}/status")]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateLeaveStatusDto dto)
    {
        var leave = await _db.LeaveRequests.FindAsync(id);
        if (leave is null) return NotFound();

        leave.Status = dto.Status;

        if (dto.Status == LeaveStatus.Approved)
        {
            for (var day = leave.StartDate.Date; day <= leave.EndDate.Date; day = day.AddDays(1))
            {
                var attendance = await _db.Attendances
                    .FirstOrDefaultAsync(a => a.EmployeeId == leave.EmployeeId && a.Date == day);

                if (attendance is null)
                    _db.Attendances.Add(new Attendance { EmployeeId = leave.EmployeeId, Date = day, Status = AttendanceStatus.OnLeave });
                else
                    attendance.Status = AttendanceStatus.OnLeave;
            }
        }

        await _db.SaveChangesAsync();
        return NoContent();
    }
}
