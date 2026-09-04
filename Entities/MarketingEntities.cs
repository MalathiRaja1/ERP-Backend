namespace ERP.Api.Entities;

public enum CampaignChannel
{
    Email,
    SocialMedia,
    Ppc,
    Event,
    ColdOutreach,
    Other
}

public enum CampaignStatus
{
    Planned,
    Active,
    Completed,
    Cancelled
}

public class Campaign
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public CampaignChannel Channel { get; set; }
    public CampaignStatus Status { get; set; } = CampaignStatus.Planned;
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public decimal Budget { get; set; }
    public decimal ActualSpend { get; set; }

    public ICollection<Lead> Leads { get; set; } = new List<Lead>();
}

public enum LeadSource
{
    Website,
    Referral,
    ColdCall,
    SocialMedia,
    Advertisement,
    Campaign,
    Other
}

public enum LeadStatus
{
    New,
    Contacted,
    Qualified,
    ProposalSent,
    Won,
    Lost
}

public class Lead
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty; // contact person's name
    public string? CompanyName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public LeadSource Source { get; set; } = LeadSource.Other;
    public LeadStatus Status { get; set; } = LeadStatus.New;
    public decimal? EstimatedValue { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public int? CampaignId { get; set; }
    public Campaign? Campaign { get; set; }

    public int? AssignedToEmployeeId { get; set; }
    public Employee? AssignedToEmployee { get; set; }

    // Set once a lead is marked Won and converted into a real Customer for the sales pipeline
    public int? ConvertedCustomerId { get; set; }
    public Customer? ConvertedCustomer { get; set; }

    public ICollection<LeadActivity> Activities { get; set; } = new List<LeadActivity>();
}

public enum LeadActivityType
{
    Call,
    Email,
    Meeting,
    Note
}

public class LeadActivity
{
    public int Id { get; set; }

    public int LeadId { get; set; }
    public Lead? Lead { get; set; }

    public LeadActivityType ActivityType { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime ActivityDate { get; set; } = DateTime.UtcNow;
    public string? CreatedByUserId { get; set; }
}
