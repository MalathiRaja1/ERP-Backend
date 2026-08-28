using ERP.Api.Data;
using ERP.Api.DTOs.Hr;
using ERP.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EmployeesController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public EmployeesController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<ActionResult<List<EmployeeDto>>> GetAll([FromQuery] int? departmentId, [FromQuery] string? search)
    {
        var query = _db.Employees.Include(e => e.User).Include(e => e.Department).Where(e => e.IsActive).AsQueryable();

        if (departmentId.HasValue) query = query.Where(e => e.DepartmentId == departmentId.Value);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(e => e.User!.FullName.Contains(search) || e.EmployeeCode.Contains(search));

        var employees = await query.ToListAsync();

        return Ok(employees.Select(e => new EmployeeDto(
            e.Id, e.EmployeeCode, e.User?.FullName ?? "", e.User?.Email ?? "",
            e.DepartmentId, e.Department?.Name ?? "", e.JobTitle,
            e.Phone, e.HireDate, e.Salary, e.IsActive)));
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<ActionResult<EmployeeDto>> GetById(int id)
    {
        var e = await _db.Employees.Include(x => x.User).Include(x => x.Department)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (e is null) return NotFound();

        return Ok(new EmployeeDto(
            e.Id, e.EmployeeCode, e.User?.FullName ?? "", e.User?.Email ?? "",
            e.DepartmentId, e.Department?.Name ?? "", e.JobTitle,
            e.Phone, e.HireDate, e.Salary, e.IsActive));
    }

    // Creates the login (ApplicationUser, role=Employee) and the Employee master record together
    [HttpPost]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<ActionResult<EmployeeDto>> Create(CreateEmployeeDto dto)
    {
        if (await _db.Employees.AnyAsync(e => e.EmployeeCode == dto.EmployeeCode))
            return Conflict($"Employee code '{dto.EmployeeCode}' already exists.");

        var user = new ApplicationUser { UserName = dto.Email, Email = dto.Email, FullName = dto.FullName };
        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            return BadRequest(result.Errors.Select(err => err.Description));

        await _userManager.AddToRoleAsync(user, "Employee");

        var employee = new Employee
        {
            EmployeeCode = dto.EmployeeCode,
            UserId = user.Id,
            DepartmentId = dto.DepartmentId,
            JobTitle = dto.JobTitle,
            Phone = dto.Phone,
            Salary = dto.Salary,
            HireDate = DateTime.SpecifyKind(dto.HireDate, DateTimeKind.Utc)
        };
        _db.Employees.Add(employee);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = employee.Id },
            new EmployeeDto(employee.Id, employee.EmployeeCode, user.FullName, user.Email!,
                employee.DepartmentId, "", employee.JobTitle, employee.Phone, employee.HireDate, employee.Salary, true));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<IActionResult> Update(int id, UpdateEmployeeDto dto)
    {
        var employee = await _db.Employees.FindAsync(id);
        if (employee is null) return NotFound();

        employee.DepartmentId = dto.DepartmentId;
        employee.JobTitle = dto.JobTitle;
        employee.Phone = dto.Phone;
        employee.Salary = dto.Salary;
        employee.IsActive = dto.IsActive;

        await _db.SaveChangesAsync();
        return NoContent();
    }

    // Soft delete (deactivate + lock login) — preserves attendance/payroll history
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<IActionResult> Deactivate(int id)
    {
        var employee = await _db.Employees.FindAsync(id);
        if (employee is null) return NotFound();

        employee.IsActive = false;
        var user = await _userManager.FindByIdAsync(employee.UserId);
        if (user is not null)
        {
            user.IsActive = false;
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
        }

        await _db.SaveChangesAsync();
        return NoContent();
    }
}
