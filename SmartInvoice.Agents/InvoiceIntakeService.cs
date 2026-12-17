using System.Security.Cryptography;
using SmartInvoice.Core.Invoices;

namespace SmartInvoice.Agents;

public record IntakeResult(Invoice Invoice, bool IsDuplicate);

public class InvoiceIntakeService(InvoiceExtractor extractor, IInvoiceStore store, IFileStorage files)
{
    public async Task<IntakeResult> ProcessAsync(string fileName, string contentType, byte[] data, CancellationToken ct)
    {
        // 1. بصمة المحتوى
        var hash = Convert.ToHexString(SHA256.HashData(data));

        // 2. اتعملت قبل كده؟ ما ندفعش لـ Claude تاني
        var existing = await store.FindByHashAsync(hash, ct);
        if (existing is not null) return new(existing, IsDuplicate: true);

        // 3. الاستخراج + التحقق
        var result = await extractor.ExtractFromFileAsync(data, contentType, ct);

        // 4. حفظ الملف (الامتداد من النوع اللي اتحقق منه، مش من اسم المستخدم)
        var extension = contentType switch
        {
            "image/png" => ".png",
            "image/jpeg" => ".jpg",
            "application/pdf" => ".pdf",
            _ => throw new ArgumentOutOfRangeException(nameof(contentType))
        };
        var storedPath = await files.SaveAsync(data, extension, ct);

        // 5. حفظ الفاتورة
        var invoice = Invoice.Create(Path.GetFileName(fileName), storedPath, contentType, hash,
            result.Invoice, result.Errors, result.VatRateUsed);

        await store.AddAsync(invoice, ct);
        await store.SaveChangesAsync(ct);

        return new(invoice, IsDuplicate: false);
    }
}