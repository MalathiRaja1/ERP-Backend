namespace ERP.Api.Entities;

public class Department
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ManagerUserId { get; set; }

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}

public class Employee
{
    public int Id { get; set; }
    public string EmployeeCode { get; set; } = string.Empty; // e.g. EMP-0001, shown on master + attendance

    public string UserId { get; set; } = string.Empty; // links to ApplicationUser (login credentials)
    public ApplicationUser? User { get; set; }

    public int DepartmentId { get; set; }
    public Department? Department { get; set; }

    public string JobTitle { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public DateTime HireDate { get; set; } = DateTime.UtcNow;
    public decimal Salary { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<LeaveRequest> LeaveRequests { get; set; } = new List<LeaveRequest>();
    public ICollection<PayrollRun> PayrollRuns { get; set; } = new List<PayrollRun>();
    public ICollection<Attendance> AttendanceRecords { get; set; } = new List<Attendance>();
}

public enum AttendanceStatus
{
    Present,
    Absent,
    HalfDay,
    OnLeave
}

// One record per employee per day. CheckIn/CheckOut let a kiosk-style punch flow populate it incrementally.
public class Attendance
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public DateTime Date { get; set; } // date-only in practice; time portion ignored
    public DateTime? CheckIn { get; set; }
    public DateTime? CheckOut { get; set; }
    public AttendanceStatus Status { get; set; } = AttendanceStatus.Present;
    public string? Notes { get; set; }
}

public enum LeaveType
{
    Annual,
    Sick,
    Unpaid,
    Other
}

public enum LeaveStatus
{
    Pending,
    Approved,
    Rejected
}

public class LeaveRequest
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public LeaveType Type { get; set; }
    public LeaveStatus Status { get; set; } = LeaveStatus.Pending;
    public string? Reason { get; set; }
}

public class PayrollRun
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public decimal GrossPay { get; set; }
    public decimal Deductions { get; set; }
    public decimal NetPay { get; set; }
    public DateTime? PaidOn { get; set; }
}
