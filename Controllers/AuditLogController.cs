using ERP.Api.Data;
using ERP.Api.DTOs;
using ERP.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AuditLogController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public AuditLogController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<AuditLogDto>>> GetAll(
        [FromQuery] string? entityName,
        [FromQuery] string? userName,
        [FromQuery] AuditAction? action,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int take = 200)
    {
        var query = _db.AuditLogs.AsQueryable();

        if (!string.IsNullOrWhiteSpace(entityName)) query = query.Where(a => a.EntityName == entityName);
        if (!string.IsNullOrWhiteSpace(userName)) query = query.Where(a => a.UserName == userName);
        if (action.HasValue) query = query.Where(a => a.Action == action.Value);
        if (from.HasValue) query = query.Where(a => a.Timestamp >= DateTime.SpecifyKind(from.Value, DateTimeKind.Utc));
        if (to.HasValue) query = query.Where(a => a.Timestamp <= DateTime.SpecifyKind(to.Value, DateTimeKind.Utc));

        var logs = await query
            .OrderByDescending(a => a.Timestamp)
            .Take(Math.Min(take, 500))
            .Select(a => new AuditLogDto(a.Id, a.Timestamp, a.UserName, a.Action, a.EntityName, a.EntityId, a.Summary))
            .ToListAsync();

        return Ok(logs);
    }

    // Distinct entity names seen so far, to populate a filter dropdown on the frontend
    [HttpGet("entity-names")]
    public async Task<ActionResult<List<string>>> GetEntityNames() =>
        await _db.AuditLogs.Select(a => a.EntityName).Distinct().OrderBy(n => n).ToListAsync();

    // Full change history for one specific record — e.g. every edit ever made to Product #17
    [HttpGet("history/{entityName}/{entityId}")]
    public async Task<ActionResult<List<AuditLogDto>>> GetHistory(string entityName, string entityId)
    {
        var logs = await _db.AuditLogs
            .Where(a => a.EntityName == entityName && a.EntityId == entityId)
            .OrderByDescending(a => a.Timestamp)
            .Select(a => new AuditLogDto(a.Id, a.Timestamp, a.UserName, a.Action, a.EntityName, a.EntityId, a.Summary))
            .ToListAsync();

        return Ok(logs);
    }
}
