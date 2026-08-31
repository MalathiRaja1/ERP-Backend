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
public class LeaveRequestsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IEmailService _email;
    public LeaveRequestsController(ApplicationDbContext db, IEmailService email)
    {
        _db = db;
        _email = email;
    }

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

    // Approving marks matching attendance days as OnLeave so payroll deductions stay consistent,
    // and emails the employee their approval/rejection decision.
    [HttpPatch("{id}/status")]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateLeaveStatusDto dto)
    {
        var leave = await _db.LeaveRequests.Include(l => l.Employee!).ThenInclude(e => e.User).FirstOrDefaultAsync(l => l.Id == id);
        if (leave is null) return NotFound();

        leave.Status = dto.Status;

        if (dto.Status == LeaveStatus.Approved)
        {
            for (var day = leave.StartDate.Date; day <= leave.EndDate.Date; day = day.AddDays(1))
            {
                var utcDay = DateTime.SpecifyKind(day, DateTimeKind.Utc);
                var attendance = await _db.Attendances
                    .FirstOrDefaultAsync(a => a.EmployeeId == leave.EmployeeId && a.Date == utcDay);

                if (attendance is null)
                    _db.Attendances.Add(new Attendance { EmployeeId = leave.EmployeeId, Date = utcDay, Status = AttendanceStatus.OnLeave });
                else
                    attendance.Status = AttendanceStatus.OnLeave;
            }
        }

        await _db.SaveChangesAsync();

        if (dto.Status is LeaveStatus.Approved or LeaveStatus.Rejected && leave.Employee?.User?.Email is not null)
        {
            var decision = dto.Status == LeaveStatus.Approved ? "approved" : "rejected";
            var html = $@"
                <p>Hi {leave.Employee.User.FullName},</p>
                <p>Your leave request from <b>{leave.StartDate:d}</b> to <b>{leave.EndDate:d}</b> ({leave.Type}) has been <b>{decision}</b>.</p>";
            await _email.SendAsync(leave.Employee.User.Email, leave.Employee.User.FullName, $"Leave Request {decision}", html);
        }

        return NoContent();
    }
}
