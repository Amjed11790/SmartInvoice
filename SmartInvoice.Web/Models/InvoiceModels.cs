namespace SmartInvoice.Web.Models;

// نسخة الـ Web من عقد الـ Api. لازم تطابق شكل الـ JSON
public enum InvoiceStatus { NeedsReview, ReadyForApproval, Approved, Rejected }

public record InvoiceDto(
    Guid Id, InvoiceStatus Status, bool Duplicate, string FileName, string ContentType,
    string? InvoiceNumber, DateOnly? IssueDate, string? SupplierName, string? SupplierVatNumber,
    decimal? Subtotal, decimal? VatAmount, decimal? Total, decimal? VatRateUsed,
    IReadOnlyList<string> Errors, DateTime CreatedAt,
    string? ReviewedBy, DateTime? ReviewedAt, string? RejectionReason);

public record DuplicateDto(Guid Id, string? InvoiceNumber, InvoiceStatus Status, DateTime CreatedAt);

public record InvoiceDetailsDto(InvoiceDto Invoice, IReadOnlyList<DuplicateDto> PossibleDuplicates);

public record ErrorDto(string Error);

// نتيجة أي عملية على الـ Api: يا قيمة يا رسالة خطأ
public record ApiResult<T>(T? Value, string? Error)
{
    public bool Ok => Error is null;
}