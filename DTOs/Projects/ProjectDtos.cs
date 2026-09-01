using ERP.Api.Entities;

namespace ERP.Api.DTOs.Projects;

public record ProjectDto(
    int Id, string Code, string Name, string? Description,
    int? CustomerId, string? CustomerName,
    int? ManagerEmployeeId, string? ManagerName,
    DateTime StartDate, DateTime? EndDate, decimal Budget, ProjectStatus Status,
    int MemberCount, int TaskCount, int CompletedTaskCount,
    decimal InvoicedRevenue);

public record CreateProjectDto(
    string Code, string Name, string? Description,
    int? CustomerId, int? ManagerEmployeeId,
    DateTime StartDate, DateTime? EndDate, decimal Budget);

public record UpdateProjectStatusDto(ProjectStatus Status);

public record ProjectMemberDto(int Id, int EmployeeId, string EmployeeName, string EmployeeCode, string RoleOnProject);
public record AddProjectMemberDto(int EmployeeId, string RoleOnProject);

public record MilestoneDto(int Id, string Name, DateTime DueDate, MilestoneStatus Status, DateTime? CompletedDate, int TaskCount, int CompletedTaskCount);
public record CreateMilestoneDto(string Name, DateTime DueDate);
public record UpdateMilestoneStatusDto(MilestoneStatus Status);

public record ProjectTaskDto(
    int Id, int? MilestoneId, string? MilestoneName, string Title, string? Description,
    int? AssignedToEmployeeId, string? AssignedToName,
    ProjectTaskStatus Status, TaskPriority Priority, DateTime? DueDate, DateTime? CompletedDate);

public record CreateProjectTaskDto(
    int? MilestoneId, string Title, string? Description,
    int? AssignedToEmployeeId, TaskPriority Priority, DateTime? DueDate);

public record UpdateProjectTaskStatusDto(ProjectTaskStatus Status);

public record ProjectSummaryDto(decimal Budget, decimal InvoicedRevenue, decimal RemainingBudget, int TotalTasks, int CompletedTasks, double TaskCompletionPercent);
