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
public class CampaignsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public CampaignsController(ApplicationDbContext db) => _db = db;

    private static CampaignDto ToDto(Campaign c) => new(
        c.Id, c.Name, c.Description, c.Channel, c.Status, c.StartDate, c.EndDate, c.Budget, c.ActualSpend,
        c.Leads.Count, c.Leads.Count(l => l.Status == LeadStatus.Won),
        c.Leads.Where(l => l.Status == LeadStatus.Won).Sum(l => l.EstimatedValue ?? 0));

    [HttpGet]
    public async Task<ActionResult<List<CampaignDto>>> GetAll([FromQuery] CampaignStatus? status)
    {
        var query = _db.Campaigns.Include(c => c.Leads).AsQueryable();
        if (status.HasValue) query = query.Where(c => c.Status == status.Value);

        var campaigns = await query.OrderByDescending(c => c.StartDate).ToListAsync();
        return Ok(campaigns.Select(ToDto));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CampaignDto>> GetById(int id)
    {
        var campaign = await _db.Campaigns.Include(c => c.Leads).FirstOrDefaultAsync(c => c.Id == id);
        return campaign is null ? NotFound() : Ok(ToDto(campaign));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,SalesExecutive")]
    public async Task<ActionResult<CampaignDto>> Create(CreateCampaignDto dto)
    {
        var campaign = new Campaign
        {
            Name = dto.Name,
            Description = dto.Description,
            Channel = dto.Channel,
            StartDate = DateTime.SpecifyKind(dto.StartDate, DateTimeKind.Utc),
            EndDate = dto.EndDate.HasValue ? DateTime.SpecifyKind(dto.EndDate.Value, DateTimeKind.Utc) : null,
            Budget = dto.Budget,
            ActualSpend = dto.ActualSpend
        };
        _db.Campaigns.Add(campaign);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = campaign.Id }, ToDto(campaign));
    }

    [HttpPatch("{id}/status")]
    [Authorize(Roles = "Admin,SalesExecutive")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateCampaignStatusDto dto)
    {
        var campaign = await _db.Campaigns.FindAsync(id);
        if (campaign is null) return NotFound();
        campaign.Status = dto.Status;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
