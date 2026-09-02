namespace ERP.Api.DTOs.Gst;

public record EwayBillDto(
    int Id, int InvoiceId, string EwayBillNumber, string? TransporterName, string? TransporterGstin,
    string? VehicleNumber, int? DistanceKm, DateTime GeneratedDate, DateTime? ValidUntil);

public record RecordEwayBillDto(
    string EwayBillNumber, string? TransporterName, string? TransporterGstin,
    string? VehicleNumber, int? DistanceKm, DateTime GeneratedDate, DateTime? ValidUntil);
