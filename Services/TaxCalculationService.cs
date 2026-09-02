namespace ERP.Api.Services;

public record TaxBreakdown(decimal Cgst, decimal Sgst, decimal Igst, decimal TotalTax);

public interface ITaxCalculationService
{
    TaxBreakdown Calculate(decimal taxableAmount, decimal taxRatePercent, string companyState, string? customerState);
}

public class TaxCalculationService : ITaxCalculationService
{
    // Ignores spaces and casing so "Tamil Nadu", "tamilnadu", "TAMIL NADU" all match each other.
    private static string Normalize(string s) => s.Replace(" ", "").Trim().ToLowerInvariant();

    public TaxBreakdown Calculate(decimal taxableAmount, decimal taxRatePercent, string companyState, string? customerState)
    {
        var isIntraState = !string.IsNullOrWhiteSpace(customerState) &&
            Normalize(companyState) == Normalize(customerState);

        var totalTax = Math.Round(taxableAmount * taxRatePercent / 100m, 2);

        if (isIntraState)
        {
            var half = Math.Round(totalTax / 2m, 2);
            return new TaxBreakdown(half, half, 0, half + half);
        }

        return new TaxBreakdown(0, 0, totalTax, totalTax);
    }
}
