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
public class DepartmentsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public DepartmentsController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<DepartmentDto>>> GetAll() =>
        await _db.Departments.Select(d => new DepartmentDto(d.Id, d.Name, d.ManagerUserId)).ToListAsync();

    [HttpPost]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<ActionResult<DepartmentDto>> Create(CreateDepartmentDto dto)
    {
        var department = new Department { Name = dto.Name, ManagerUserId = dto.ManagerUserId };
        _db.Departments.Add(department);
        await _db.SaveChangesAsync();
        return Ok(new DepartmentDto(department.Id, department.Name, department.ManagerUserId));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<IActionResult> Update(int id, CreateDepartmentDto dto)
    {
        var department = await _db.Departments.FindAsync(id);
        if (department is null) return NotFound();
        department.Name = dto.Name;
        department.ManagerUserId = dto.ManagerUserId;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<IActionResult> Delete(int id)
    {
        var department = await _db.Departments.FindAsync(id);
        if (department is null) return NotFound();
        if (await _db.Employees.AnyAsync(e => e.DepartmentId == id))
            return Conflict("Cannot delete a department that has employees assigned to it.");
        _db.Departments.Remove(department);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
