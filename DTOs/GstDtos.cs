using ERP.Api.Entities;

namespace ERP.Api.DTOs.Gst;

public record CompanySettingsDto(string CompanyName, string Gstin, string Address, string State, string? DefaultTermsAndConditions);
public record UpdateCompanySettingsDto(string CompanyName, string Gstin, string Address, string State, string? DefaultTermsAndConditions);

public record TaxBreakdownDto(decimal Subtotal, decimal Cgst, decimal Sgst, decimal Igst, decimal TotalTax, decimal GrandTotal);
