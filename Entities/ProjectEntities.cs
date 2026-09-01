namespace ERP.Api.Entities;

public enum ProjectStatus
{
    Planning,
    Active,
    OnHold,
    Completed,
    Cancelled
}

public class Project
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty; // e.g. PRJ-001
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public int? CustomerId { get; set; } // optional — link to the client this project is for
    public Customer? Customer { get; set; }

    public int? ManagerEmployeeId { get; set; }
    public Employee? ManagerEmployee { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public decimal Budget { get; set; }
    public ProjectStatus Status { get; set; } = ProjectStatus.Planning;

    public ICollection<ProjectMember> Members { get; set; } = new List<ProjectMember>();
    public ICollection<ProjectMilestone> Milestones { get; set; } = new List<ProjectMilestone>();
    public ICollection<ProjectTask> Tasks { get; set; } = new List<ProjectTask>();
}

public class ProjectMember
{
    public int Id { get; set; }

    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public string RoleOnProject { get; set; } = string.Empty; // e.g. "Developer", "Designer", "QA"
}

public enum MilestoneStatus
{
    Pending,
    Completed
}

public class ProjectMilestone
{
    public int Id { get; set; }

    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    public string Name { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public MilestoneStatus Status { get; set; } = MilestoneStatus.Pending;
    public DateTime? CompletedDate { get; set; }

    public ICollection<ProjectTask> Tasks { get; set; } = new List<ProjectTask>();
}

public enum ProjectTaskStatus
{
    Todo,
    InProgress,
    Done
}

public enum TaskPriority
{
    Low,
    Medium,
    High
}

public class ProjectTask
{
    public int Id { get; set; }

    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    public int? MilestoneId { get; set; } // optional — a task doesn't have to belong to a milestone
    public ProjectMilestone? Milestone { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public int? AssignedToEmployeeId { get; set; }
    public Employee? AssignedToEmployee { get; set; }

    public ProjectTaskStatus Status { get; set; } = ProjectTaskStatus.Todo;
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public DateTime? DueDate { get; set; }
    public DateTime? CompletedDate { get; set; }
}
