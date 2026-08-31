using ERP.Api.Entities;

namespace ERP.Api.DTOs;

public record AuditLogDto(
    int Id, DateTime Timestamp, string? UserName, AuditAction Action,
    string EntityName, string EntityId, string? Summary);
