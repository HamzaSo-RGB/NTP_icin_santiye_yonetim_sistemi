namespace SantiyeYS.Business.Services;

/// <summary>
/// Hakediş kesinti ve vergi oranları ile para yuvarlama kuralını tek merkezde toplayan yapılandırma sınıfı.
/// Not: Oranlar örnek oranlardır, yürürlükteki mevzuata göre güncellenmelidir.
/// </summary>
public static class ProgressPaymentRates
{
    public const decimal DefaultVatRate = 20m;
    public const decimal StampTaxRate = 0.00948m; // Binde 9,48

    /// <summary>
    /// Tüm para hesaplamaları için standart iki hane yuvarlama kuralı.
    /// </summary>
    public static decimal RoundCurrency(decimal amount)
    {
        return Math.Round(amount, 2, MidpointRounding.AwayFromZero);
    }
}

/// <summary>
/// Hakediş kesinti hesaplaması için bağlam verisi.
/// </summary>
public record DeductionContext(
    decimal GrossAmount,
    decimal RetentionRate,
    decimal AdvanceDeduction,
    decimal WithholdingRate
);

/// <summary>
/// Hakediş kesinti kuralı strateji arayüzü.
/// </summary>
public interface IDeductionRule
{
    string RuleName { get; }
    decimal Calculate(DeductionContext context);
}

/// <summary>
/// Sözleşme teminat kesintisi kuralı.
/// </summary>
public class RetentionDeductionRule : IDeductionRule
{
    public string RuleName => "Teminat Kesintisi";

    public decimal Calculate(DeductionContext context)
    {
        if (context.RetentionRate <= 0 || context.GrossAmount <= 0) return 0m;
        return ProgressPaymentRates.RoundCurrency(context.GrossAmount * (context.RetentionRate / 100m));
    }
}

/// <summary>
/// Taşeron avans mahsubu kesinti kuralı.
/// </summary>
public class AdvanceDeductionRule : IDeductionRule
{
    public string RuleName => "Avans Mahsubu";

    public decimal Calculate(DeductionContext context)
    {
        return context.AdvanceDeduction > 0
            ? ProgressPaymentRates.RoundCurrency(context.AdvanceDeduction)
            : 0m;
    }
}

/// <summary>
/// Damga vergisi kesinti kuralı (binde 9,48).
/// </summary>
public class StampTaxDeductionRule : IDeductionRule
{
    public string RuleName => "Damga Vergisi";

    public decimal Calculate(DeductionContext context)
    {
        if (context.GrossAmount <= 0) return 0m;
        return ProgressPaymentRates.RoundCurrency(context.GrossAmount * ProgressPaymentRates.StampTaxRate);
    }
}

/// <summary>
/// Opsiyonel stopaj kesinti kuralı.
/// </summary>
public class WithholdingTaxDeductionRule : IDeductionRule
{
    public string RuleName => "Stopaj Kesintisi";

    public decimal Calculate(DeductionContext context)
    {
        if (context.WithholdingRate <= 0 || context.GrossAmount <= 0) return 0m;
        return ProgressPaymentRates.RoundCurrency(context.GrossAmount * (context.WithholdingRate / 100m));
    }
}
