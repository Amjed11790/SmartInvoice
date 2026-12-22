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

        // 3-ب. تكرار محتمل: نفس المورّد + نفس رقم الفاتورة، بس ملف مختلف
        var errors = result.Errors.ToList();
        if (result.Invoice is { } extracted)
        {
            var dups = await store.FindPossibleDuplicatesAsync(
                extracted.SupplierVatNumber, extracted.InvoiceNumber, excludeId: null, ct);

            if (dups.Count > 0)
            {
                var approved = dups.Count(d => d.Status == InvoiceStatus.Approved);

                errors.Add(approved > 0
                    ? $"⚠️ تكرار محتمل: الفاتورة {extracted.InvoiceNumber} من نفس المورّد " +
                      $"اتعمدت قبل كده ({approved} نسخة معتمدة). غالباً مدفوعة، راجع قبل الاعتماد"
                    : $"تكرار محتمل: الفاتورة {extracted.InvoiceNumber} من نفس المورّد " +
                      $"مرفوعة قبل كده ({dups.Count} مرة، ولسه ما اتعمدتش)");
            }
        }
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
    result.Invoice, errors, result.VatRateUsed);

        await store.AddAsync(invoice, ct);
        await store.SaveChangesAsync(ct);

        return new(invoice, IsDuplicate: false);
    }
}