using ERP.Api.Entities;

namespace ERP.Api.DTOs.Hr;

public record LeaveRequestDto(
    int Id, int EmployeeId, string EmployeeName, string EmployeeCode,
    DateTime StartDate, DateTime EndDate, LeaveType Type, LeaveStatus Status, string? Reason);

public record CreateLeaveRequestDto(int EmployeeId, DateTime StartDate, DateTime EndDate, LeaveType Type, string? Reason);
public record UpdateLeaveStatusDto(LeaveStatus Status);

public record PayrollRunDto(
    int Id, int EmployeeId, string EmployeeName, string EmployeeCode,
    DateTime PeriodStart, DateTime PeriodEnd, decimal GrossPay, decimal Deductions, decimal NetPay,
    int AbsentDays, DateTime? PaidOn);

// Generates payroll for one employee over a period. Deductions are auto-calculated from
// Absent-status attendance days in that period (at a per-day rate of monthly salary / 30),
// on top of any additional manual deduction the user enters.
public record GeneratePayrollDto(int EmployeeId, DateTime PeriodStart, DateTime PeriodEnd, decimal AdditionalDeductions);
