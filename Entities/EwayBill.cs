namespace ERP.Api.Entities;

// Manually recorded once YOU generate the actual e-way bill through the government portal
// or your GSP/transporter's system — this system does not generate a live e-way bill itself.
public class EwayBill
{
    public int Id { get; set; }

    public int InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }

    public string EwayBillNumber { get; set; } = string.Empty;
    public string? TransporterName { get; set; }
    public string? TransporterGstin { get; set; }
    public string? VehicleNumber { get; set; }
    public int? DistanceKm { get; set; }
    public DateTime GeneratedDate { get; set; }
    public DateTime? ValidUntil { get; set; }
}
