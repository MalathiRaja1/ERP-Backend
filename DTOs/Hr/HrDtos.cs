using ERP.Api.Entities;

namespace ERP.Api.DTOs.Hr;

public record DepartmentDto(int Id, string Name, string? ManagerUserId);
public record CreateDepartmentDto(string Name, string? ManagerUserId);

public record EmployeeDto(
    int Id, string EmployeeCode, string FullName, string Email,
    int DepartmentId, string DepartmentName, string JobTitle,
    string? Phone, DateTime HireDate, decimal Salary, bool IsActive);

// Creates the ApplicationUser (login) + Employee record together
public record CreateEmployeeDto(
    string EmployeeCode, string FullName, string Email, string Password,
    int DepartmentId, string JobTitle, string? Phone, decimal Salary, DateTime HireDate);

public record UpdateEmployeeDto(
    int DepartmentId, string JobTitle, string? Phone, decimal Salary, bool IsActive);

public record AttendanceDto(
    int Id, int EmployeeId, string EmployeeName, string EmployeeCode,
    DateTime Date, DateTime? CheckIn, DateTime? CheckOut, AttendanceStatus Status, string? Notes);

public record CheckInDto(int EmployeeId);
public record CheckOutDto(int EmployeeId);
public record MarkAttendanceDto(int EmployeeId, DateTime Date, AttendanceStatus Status, string? Notes);
