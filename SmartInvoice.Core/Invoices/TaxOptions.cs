using System.ComponentModel.DataAnnotations;

namespace SmartInvoice.Core.Invoices;

public class TaxOptions
{
    public const string SectionName = "Tax";

    [Range(0.0, 1.0, ErrorMessage = "VatRate لازم يكون كسر بين 0 و 1 (مثلاً 0.15 مش 15)")]
    public decimal VatRate { get; set; }

    [Range(0.0, 1.0)]
    public decimal Tolerance { get; set; } = 0.01m;

    [Required, RegularExpression("^[A-Z]{2}$", ErrorMessage = "CountryCode حرفين كابيتال (SA, AE)")]
    public string CountryCode { get; set; } = "SA";
}