using ERP.Api.Entities;

namespace ERP.Api.DTOs.Marketing;

public record CampaignDto(
    int Id, string Name, string? Description, CampaignChannel Channel, CampaignStatus Status,
    DateTime StartDate, DateTime? EndDate, decimal Budget, decimal ActualSpend,
    int LeadCount, int WonLeadCount, decimal WonValue);

public record CreateCampaignDto(
    string Name, string? Description, CampaignChannel Channel,
    DateTime StartDate, DateTime? EndDate, decimal Budget, decimal ActualSpend);

public record UpdateCampaignStatusDto(CampaignStatus Status);

public record LeadDto(
    int Id, string Name, string? CompanyName, string? Email, string? Phone,
    LeadSource Source, LeadStatus Status, decimal? EstimatedValue, string? Notes, DateTime CreatedDate,
    int? CampaignId, string? CampaignName,
    int? AssignedToEmployeeId, string? AssignedToName,
    int? ConvertedCustomerId);

public record CreateLeadDto(
    string Name, string? CompanyName, string? Email, string? Phone,
    LeadSource Source, decimal? EstimatedValue, string? Notes,
    int? CampaignId, int? AssignedToEmployeeId);

public record UpdateLeadStatusDto(LeadStatus Status);

public record LeadActivityDto(int Id, LeadActivityType ActivityType, string Description, DateTime ActivityDate, string? CreatedByUserName);
public record CreateLeadActivityDto(LeadActivityType ActivityType, string Description);

// Used when marking a lead Won — creates the actual Customer record so it flows into Sales/Quotations
public record ConvertLeadDto(string? Gstin, string? State, string? Address, decimal CreditLimit);
