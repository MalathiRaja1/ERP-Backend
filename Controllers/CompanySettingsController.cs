using ERP.Api.Data;
using ERP.Api.DTOs.Gst;
using ERP.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CompanySettingsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public CompanySettingsController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<CompanySettingsDto>> Get()
    {
        var settings = await _db.CompanySettings.FirstOrDefaultAsync();
        settings ??= new CompanySettings(); // return sensible empty defaults if never configured yet

        return Ok(new CompanySettingsDto(settings.CompanyName, settings.Gstin, settings.Address, settings.State, settings.DefaultTermsAndConditions));
    }

    [HttpPut]
    [Authorize(Roles = "Admin,Accountant")]
    public async Task<ActionResult<CompanySettingsDto>> Update(UpdateCompanySettingsDto dto)
    {
        var settings = await _db.CompanySettings.FirstOrDefaultAsync();
        if (settings is null)
        {
            settings = new CompanySettings();
            _db.CompanySettings.Add(settings);
        }

        settings.CompanyName = dto.CompanyName;
        settings.Gstin = dto.Gstin;
        settings.Address = dto.Address;
        settings.State = dto.State;
        settings.DefaultTermsAndConditions = dto.DefaultTermsAndConditions;

        await _db.SaveChangesAsync();

        return Ok(new CompanySettingsDto(settings.CompanyName, settings.Gstin, settings.Address, settings.State, settings.DefaultTermsAndConditions));
    }
}
