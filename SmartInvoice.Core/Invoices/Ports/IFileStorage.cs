namespace SmartInvoice.Core.Invoices;

public interface IFileStorage
{
    // بيرجّع المسار النسبي للملف المحفوظ
    Task<string> SaveAsync(byte[] data, string extension, CancellationToken ct);
    Stream OpenRead(string storedPath);
}