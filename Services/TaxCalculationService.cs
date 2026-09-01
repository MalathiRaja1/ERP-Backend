namespace ERP.Api.Services;

public record TaxBreakdown(decimal Cgst, decimal Sgst, decimal Igst, decimal TotalTax);

public interface ITaxCalculationService
{
    // Same state as the company → intra-state → CGST + SGST (split evenly).
    // Different state → inter-state → IGST (full rate).
    TaxBreakdown Calculate(decimal taxableAmount, decimal taxRatePercent, string companyState, string? customerState);
}

public class TaxCalculationService : ITaxCalculationService
{
    public TaxBreakdown Calculate(decimal taxableAmount, decimal taxRatePercent, string companyState, string? customerState)
    {
        var isIntraState = !string.IsNullOrWhiteSpace(customerState) &&
            string.Equals(companyState.Trim(), customerState.Trim(), StringComparison.OrdinalIgnoreCase);

        var totalTax = Math.Round(taxableAmount * taxRatePercent / 100m, 2);

        if (isIntraState)
        {
            var half = Math.Round(totalTax / 2m, 2);
            return new TaxBreakdown(half, half, 0, half + half);
        }

        return new TaxBreakdown(0, 0, totalTax, totalTax);
    }
}
