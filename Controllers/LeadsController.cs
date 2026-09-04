using ERP.Api.Data;
using ERP.Api.DTOs.Marketing;
using ERP.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LeadsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public LeadsController(ApplicationDbContext db) => _db = db;

    private static LeadDto ToDto(Lead l) => new(
        l.Id, l.Name, l.CompanyName, l.Email, l.Phone,
        l.Source, l.Status, l.EstimatedValue, l.Notes, l.CreatedDate,
        l.CampaignId, l.Campaign?.Name,
        l.AssignedToEmployeeId, l.AssignedToEmployee?.User?.FullName,
        l.ConvertedCustomerId);

    [HttpGet]
    public async Task<ActionResult<List<LeadDto>>> GetAll(
        [FromQuery] LeadStatus? status, [FromQuery] int? campaignId, [FromQuery] int? assignedToEmployeeId)
    {
        var query = _db.Leads
            .Include(l => l.Campaign)
            .Include(l => l.AssignedToEmployee!).ThenInclude(e => e.User)
            .AsQueryable();

        if (status.HasValue) query = query.Where(l => l.Status == status.Value);
        if (campaignId.HasValue) query = query.Where(l => l.CampaignId == campaignId.Value);
        if (assignedToEmployeeId.HasValue) query = query.Where(l => l.AssignedToEmployeeId == assignedToEmployeeId.Value);

        var leads = await query.OrderByDescending(l => l.CreatedDate).ToListAsync();
        return Ok(leads.Select(ToDto));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<LeadDto>> GetById(int id)
    {
        var lead = await _db.Leads
            .Include(l => l.Campaign)
            .Include(l => l.AssignedToEmployee!).ThenInclude(e => e.User)
            .FirstOrDefaultAsync(l => l.Id == id);
        return lead is null ? NotFound() : Ok(ToDto(lead));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,SalesExecutive")]
    public async Task<ActionResult<LeadDto>> Create(CreateLeadDto dto)
    {
        var lead = new Lead
        {
            Name = dto.Name,
            CompanyName = dto.CompanyName,
            Email = dto.Email,
            Phone = dto.Phone,
            Source = dto.Source,
            EstimatedValue = dto.EstimatedValue,
            Notes = dto.Notes,
            CampaignId = dto.CampaignId,
            AssignedToEmployeeId = dto.AssignedToEmployeeId
        };
        _db.Leads.Add(lead);
        await _db.SaveChangesAsync();

        var saved = await _db.Leads.Include(l => l.Campaign).Include(l => l.AssignedToEmployee!).ThenInclude(e => e.User)
            .FirstAsync(l => l.Id == lead.Id);

        return CreatedAtAction(nameof(GetById), new { id = saved.Id }, ToDto(saved));
    }

    // Status updates are free-form EXCEPT moving to Won, which requires the separate
    // /convert endpoint since that also creates a real Customer record.
    [HttpPatch("{id}/status")]
    [Authorize(Roles = "Admin,SalesExecutive")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateLeadStatusDto dto)
    {
        if (dto.Status == LeadStatus.Won)
            return BadRequest("Use POST /api/leads/{id}/convert to mark a lead Won — it also creates the Customer record.");

        var lead = await _db.Leads.FindAsync(id);
        if (lead is null) return NotFound();

        lead.Status = dto.Status;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // Marks the lead Won AND creates a real Customer from it, so it flows straight into
    // Quotations/Sales Orders without re-typing the contact's details.
    [HttpPost("{id}/convert")]
    [Authorize(Roles = "Admin,SalesExecutive")]
    public async Task<IActionResult> Convert(int id, ConvertLeadDto dto)
    {
        var lead = await _db.Leads.FindAsync(id);
        if (lead is null) return NotFound();
        if (lead.ConvertedCustomerId is not null) return Conflict("This lead has already been converted.");

        var customer = new Customer
        {
            Name = lead.CompanyName ?? lead.Name,
            Email = lead.Email,
            Phone = lead.Phone,
            Address = dto.Address,
            Gstin = dto.Gstin,
            State = dto.State,
            CreditLimit = dto.CreditLimit
        };
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();

        lead.Status = LeadStatus.Won;
        lead.ConvertedCustomerId = customer.Id;
        await _db.SaveChangesAsync();

        return Ok(new { customer.Id, customer.Name });
    }

    // ===== Activity log =====

    [HttpGet("{id}/activities")]
    public async Task<ActionResult<List<LeadActivityDto>>> GetActivities(int id)
    {
        var activities = await _db.LeadActivities
            .Where(a => a.LeadId == id)
            .OrderByDescending(a => a.ActivityDate)
            .Select(a => new LeadActivityDto(a.Id, a.ActivityType, a.Description, a.ActivityDate, a.CreatedByUserId))
            .ToListAsync();
        return Ok(activities);
    }

    [HttpPost("{id}/activities")]
    public async Task<IActionResult> AddActivity(int id, CreateLeadActivityDto dto)
    {
        var leadExists = await _db.Leads.AnyAsync(l => l.Id == id);
        if (!leadExists) return NotFound("Lead not found.");

        _db.LeadActivities.Add(new LeadActivity
        {
            LeadId = id,
            ActivityType = dto.ActivityType,
            Description = dto.Description,
            CreatedByUserId = User.FindFirst("fullName")?.Value
        });
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
