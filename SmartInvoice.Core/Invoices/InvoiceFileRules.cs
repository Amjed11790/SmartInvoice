namespace SmartInvoice.Core.Invoices;

public static class InvoiceFileRules
{
    public const long MaxBytes = 5 * 1024 * 1024; // 5 ميجا

    // التوقيع: أول bytes في كل نوع ملف
    private static readonly Dictionary<string, byte[]> Signatures = new()
    {
        ["image/png"] = [0x89, 0x50, 0x4E, 0x47],
        ["image/jpeg"] = [0xFF, 0xD8, 0xFF],
        ["application/pdf"] = [0x25, 0x50, 0x44, 0x46], // %PDF
    };

    // فحص 1: قبل قراءة الملف (من الـ headers بس)
    public static string? Validate(long length, string contentType)
    {
        if (length == 0) return "الملف فاضي";
        if (length > MaxBytes) return $"الملف أكبر من {MaxBytes / 1024 / 1024} ميجا";
        if (!Signatures.ContainsKey(contentType)) return $"نوع الملف غير مدعوم: {contentType}";
        return null;
    }

    // فحص 2: بعد قراءة الملف (المحتوى الحقيقي)
    public static string? ValidateContent(ReadOnlySpan<byte> data, string contentType) => data.StartsWith(Signatures[contentType])? null: "محتوى الملف لا يطابق نوعه (ممكن يكون امتداده متغيّر)";
}