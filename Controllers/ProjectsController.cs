using ERP.Api.Data;
using ERP.Api.DTOs.Projects;
using ERP.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProjectsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public ProjectsController(ApplicationDbContext db) => _db = db;

    private async Task<decimal> GetInvoicedRevenueAsync(int projectId) =>
        await _db.Invoices
            .Where(i => i.SalesOrder!.ProjectId == projectId)
            .SumAsync(i => (decimal?)i.TotalAmount) ?? 0;

    private static ProjectDto ToDto(Project p, int taskCount, int completedTaskCount, decimal invoicedRevenue) => new(
        p.Id, p.Code, p.Name, p.Description,
        p.CustomerId, p.Customer?.Name,
        p.ManagerEmployeeId, p.ManagerEmployee?.User?.FullName,
        p.StartDate, p.EndDate, p.Budget, p.Status,
        p.Members.Count, taskCount, completedTaskCount, invoicedRevenue);

    [HttpGet]
    public async Task<ActionResult<List<ProjectDto>>> GetAll([FromQuery] ProjectStatus? status)
    {
        var query = _db.Projects
            .Include(p => p.Customer)
            .Include(p => p.ManagerEmployee!).ThenInclude(e => e.User)
            .Include(p => p.Members)
            .Include(p => p.Tasks)
            .AsQueryable();

        if (status.HasValue) query = query.Where(p => p.Status == status.Value);

        var projects = await query.OrderByDescending(p => p.StartDate).ToListAsync();

        var dtos = new List<ProjectDto>();
        foreach (var p in projects)
        {
            var revenue = await GetInvoicedRevenueAsync(p.Id);
            dtos.Add(ToDto(p, p.Tasks.Count, p.Tasks.Count(t => t.Status == ProjectTaskStatus.Done), revenue));
        }

        return Ok(dtos);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ProjectDto>> GetById(int id)
    {
        var p = await _db.Projects
            .Include(x => x.Customer)
            .Include(x => x.ManagerEmployee!).ThenInclude(e => e.User)
            .Include(x => x.Members)
            .Include(x => x.Tasks)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (p is null) return NotFound();

        var revenue = await GetInvoicedRevenueAsync(p.Id);
        return Ok(ToDto(p, p.Tasks.Count, p.Tasks.Count(t => t.Status == ProjectTaskStatus.Done), revenue));
    }

    [HttpGet("{id}/summary")]
    public async Task<ActionResult<ProjectSummaryDto>> GetSummary(int id)
    {
        var project = await _db.Projects.Include(p => p.Tasks).FirstOrDefaultAsync(p => p.Id == id);
        if (project is null) return NotFound();

        var revenue = await GetInvoicedRevenueAsync(id);
        var total = project.Tasks.Count;
        var completed = project.Tasks.Count(t => t.Status == ProjectTaskStatus.Done);
        var percent = total == 0 ? 0 : Math.Round((double)completed / total * 100, 1);

        return Ok(new ProjectSummaryDto(project.Budget, revenue, project.Budget - revenue, total, completed, percent));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<ActionResult<ProjectDto>> Create(CreateProjectDto dto)
    {
        if (await _db.Projects.AnyAsync(p => p.Code == dto.Code))
            return Conflict($"Project code '{dto.Code}' already exists.");

        var project = new Project
        {
            Code = dto.Code,
            Name = dto.Name,
            Description = dto.Description,
            CustomerId = dto.CustomerId,
            ManagerEmployeeId = dto.ManagerEmployeeId,
            StartDate = DateTime.SpecifyKind(dto.StartDate, DateTimeKind.Utc),
            EndDate = dto.EndDate.HasValue ? DateTime.SpecifyKind(dto.EndDate.Value, DateTimeKind.Utc) : null,
            Budget = dto.Budget
        };
        _db.Projects.Add(project);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = project.Id },
            ToDto(project, 0, 0, 0));
    }

    [HttpPatch("{id}/status")]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateProjectStatusDto dto)
    {
        var project = await _db.Projects.FindAsync(id);
        if (project is null) return NotFound();
        project.Status = dto.Status;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ===== Team members =====

    [HttpGet("{id}/members")]
    public async Task<ActionResult<List<ProjectMemberDto>>> GetMembers(int id)
    {
        var members = await _db.ProjectMembers
            .Include(m => m.Employee!).ThenInclude(e => e.User)
            .Where(m => m.ProjectId == id)
            .Select(m => new ProjectMemberDto(m.Id, m.EmployeeId, m.Employee!.User!.FullName, m.Employee.EmployeeCode, m.RoleOnProject))
            .ToListAsync();
        return Ok(members);
    }

    [HttpPost("{id}/members")]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<IActionResult> AddMember(int id, AddProjectMemberDto dto)
    {
        var projectExists = await _db.Projects.AnyAsync(p => p.Id == id);
        if (!projectExists) return NotFound("Project not found.");

        var alreadyMember = await _db.ProjectMembers.AnyAsync(m => m.ProjectId == id && m.EmployeeId == dto.EmployeeId);
        if (alreadyMember) return Conflict("This employee is already on the project team.");

        _db.ProjectMembers.Add(new ProjectMember { ProjectId = id, EmployeeId = dto.EmployeeId, RoleOnProject = dto.RoleOnProject });
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("members/{memberId}")]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<IActionResult> RemoveMember(int memberId)
    {
        var member = await _db.ProjectMembers.FindAsync(memberId);
        if (member is null) return NotFound();
        _db.ProjectMembers.Remove(member);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ===== Milestones =====

    [HttpGet("{id}/milestones")]
    public async Task<ActionResult<List<MilestoneDto>>> GetMilestones(int id)
    {
        var milestones = await _db.ProjectMilestones
            .Include(m => m.Tasks)
            .Where(m => m.ProjectId == id)
            .OrderBy(m => m.DueDate)
            .Select(m => new MilestoneDto(m.Id, m.Name, m.DueDate, m.Status, m.CompletedDate,
                m.Tasks.Count, m.Tasks.Count(t => t.Status == ProjectTaskStatus.Done)))
            .ToListAsync();
        return Ok(milestones);
    }

    [HttpPost("{id}/milestones")]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<IActionResult> AddMilestone(int id, CreateMilestoneDto dto)
    {
        var projectExists = await _db.Projects.AnyAsync(p => p.Id == id);
        if (!projectExists) return NotFound("Project not found.");

        _db.ProjectMilestones.Add(new ProjectMilestone
        {
            ProjectId = id,
            Name = dto.Name,
            DueDate = DateTime.SpecifyKind(dto.DueDate, DateTimeKind.Utc)
        });
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPatch("milestones/{milestoneId}/status")]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<IActionResult> UpdateMilestoneStatus(int milestoneId, UpdateMilestoneStatusDto dto)
    {
        var milestone = await _db.ProjectMilestones.FindAsync(milestoneId);
        if (milestone is null) return NotFound();

        milestone.Status = dto.Status;
        milestone.CompletedDate = dto.Status == MilestoneStatus.Completed ? DateTime.UtcNow : null;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ===== Tasks =====

    [HttpGet("{id}/tasks")]
    public async Task<ActionResult<List<ProjectTaskDto>>> GetTasks(int id, [FromQuery] int? milestoneId)
    {
        var query = _db.ProjectTasks
            .Include(t => t.Milestone)
            .Include(t => t.AssignedToEmployee!).ThenInclude(e => e.User)
            .Where(t => t.ProjectId == id)
            .AsQueryable();

        if (milestoneId.HasValue) query = query.Where(t => t.MilestoneId == milestoneId.Value);

        var tasks = await query
            .Select(t => new ProjectTaskDto(
                t.Id, t.MilestoneId, t.Milestone != null ? t.Milestone.Name : null, t.Title, t.Description,
                t.AssignedToEmployeeId, t.AssignedToEmployee != null ? t.AssignedToEmployee.User!.FullName : null,
                t.Status, t.Priority, t.DueDate, t.CompletedDate))
            .ToListAsync();

        return Ok(tasks);
    }

    [HttpPost("{id}/tasks")]
    public async Task<IActionResult> AddTask(int id, CreateProjectTaskDto dto)
    {
        var projectExists = await _db.Projects.AnyAsync(p => p.Id == id);
        if (!projectExists) return NotFound("Project not found.");

        _db.ProjectTasks.Add(new ProjectTask
        {
            ProjectId = id,
            MilestoneId = dto.MilestoneId,
            Title = dto.Title,
            Description = dto.Description,
            AssignedToEmployeeId = dto.AssignedToEmployeeId,
            Priority = dto.Priority,
            DueDate = dto.DueDate.HasValue ? DateTime.SpecifyKind(dto.DueDate.Value, DateTimeKind.Utc) : null
        });
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPatch("tasks/{taskId}/status")]
    public async Task<IActionResult> UpdateTaskStatus(int taskId, UpdateProjectTaskStatusDto dto)
    {
        var task = await _db.ProjectTasks.FindAsync(taskId);
        if (task is null) return NotFound();

        task.Status = dto.Status;
        task.CompletedDate = dto.Status == ProjectTaskStatus.Done ? DateTime.UtcNow : null;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("tasks/{taskId}")]
    public async Task<IActionResult> DeleteTask(int taskId)
    {
        var task = await _db.ProjectTasks.FindAsync(taskId);
        if (task is null) return NotFound();
        _db.ProjectTasks.Remove(task);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
