namespace SmartInvoice.Core.Invoices;

public interface ITaxRateProvider
{
    // آخر نسبة سارية في تاريخ الفاتورة
    Task<decimal?> GetRateAsync(string countryCode, DateOnly date, CancellationToken ct);
}
