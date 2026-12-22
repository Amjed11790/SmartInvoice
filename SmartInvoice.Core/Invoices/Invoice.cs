namespace SmartInvoice.Core.Invoices;

public class Invoice
{
    public Guid Id { get; init; } = Guid.NewGuid();

    // الملف
    public required string FileName { get; init; }
    public required string StoredPath { get; init; }
    public required string ContentType { get; init; }
    public required string FileHash { get; init; }

    // البيانات المستخرجة (ممكن تكون null لو الاستخراج فشل)
    public string? InvoiceNumber { get; init; }
    public DateOnly? IssueDate { get; init; }
    public string? SupplierName { get; init; }
    public string? SupplierVatNumber { get; init; }
    public decimal? Subtotal { get; init; }
    public decimal? VatAmount { get; init; }
    public decimal? Total { get; init; }

    // نتيجة التحقق
    public decimal? VatRateUsed { get; init; }
    public List<string> Errors { get; init; } = [];

    // الحالة: ما بتتغيرش غير من جوه الكلاس
    public InvoiceStatus Status { get; private set; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public string? ReviewedBy { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public string? RejectionReason { get; private set; }

    public static Invoice Create(string fileName, string storedPath, string contentType, string fileHash,
        ExtractedInvoice? data, IReadOnlyList<string> errors, decimal? vatRateUsed) => new()
        {
            FileName = fileName,
            StoredPath = storedPath,
            ContentType = contentType,
            FileHash = fileHash,
            InvoiceNumber = data?.InvoiceNumber,
            IssueDate = data?.IssueDate,
            SupplierName = data?.SupplierName,
            SupplierVatNumber = data?.SupplierVatNumber,
            Subtotal = data?.Subtotal,
            VatAmount = data?.VatAmount,
            Total = data?.Total,
            VatRateUsed = vatRateUsed,
            Errors = [.. errors],
            Status = data is null || errors.Count > 0 ? InvoiceStatus.NeedsReview : InvoiceStatus.ReadyForApproval
        };

    public void Approve(string reviewer)
    {
        EnsureOpen();
        Status = InvoiceStatus.Approved;
        ReviewedBy = reviewer;
        ReviewedAt = DateTime.UtcNow;
    }

    public void Reject(string reviewer, string reason)
    {
        EnsureOpen();
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("لازم سبب للرفض");
        Status = InvoiceStatus.Rejected;
        ReviewedBy = reviewer;
        ReviewedAt = DateTime.UtcNow;
        RejectionReason = reason;
    }
    // "INV-1001" و "inv 1001" و "INV1001" ← "INV1001"
    public static string? NormalizeNumber(string? number) =>
        number is null ? null : new string(number.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    private void EnsureOpen()
    {
        if (Status is InvoiceStatus.Approved or InvoiceStatus.Rejected)
            throw new InvalidOperationException("الفاتورة اتراجعت قبل كده ولا يمكن تعديلها");
    }
}