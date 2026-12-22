using SmartInvoice.Core.Invoices;

namespace SmartInvoice.Api.Endpoints;

// العقد بين الـ Api وأي عميل (الـ Web، أو ERP...). مافيش StoredPath ولا FileHash
public record InvoiceDto(
    Guid Id, InvoiceStatus Status, bool Duplicate, string FileName, string ContentType,
    string? InvoiceNumber, DateOnly? IssueDate, string? SupplierName, string? SupplierVatNumber,
    decimal? Subtotal, decimal? VatAmount, decimal? Total, decimal? VatRateUsed,
    IReadOnlyList<string> Errors, DateTime CreatedAt,
    string? ReviewedBy, DateTime? ReviewedAt, string? RejectionReason)
{
    public static InvoiceDto From(Invoice i, bool duplicate = false) => new(
        i.Id, i.Status, duplicate, i.FileName, i.ContentType,
        i.InvoiceNumber, i.IssueDate, i.SupplierName, i.SupplierVatNumber,
        i.Subtotal, i.VatAmount, i.Total, i.VatRateUsed,
        i.Errors, i.CreatedAt,
        i.ReviewedBy, i.ReviewedAt, i.RejectionReason);
}

public record DuplicateDto(Guid Id, string? InvoiceNumber, InvoiceStatus Status, DateTime CreatedAt);

public record InvoiceDetailsDto(InvoiceDto Invoice, IReadOnlyList<DuplicateDto> PossibleDuplicates);

public record ErrorDto(string Error);

// الطلبات
public record InvoiceText(string Text);

public record ReviewRequest(string Reviewer, string? Reason);