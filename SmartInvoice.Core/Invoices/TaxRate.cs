namespace SmartInvoice.Core.Invoices;

// صف جديد لكل تغيير. ما في Update على نسبة قديمة (append-only)
public class TaxRate
{
    public int Id { get; init; }
    public required string CountryCode { get; init; }
    public decimal Rate { get; init; }
    public DateOnly EffectiveFrom { get; init; }
}