using SmartInvoice.Core.Invoices;

namespace SmartInvoice.Infrastructure.Persistence;

internal sealed class LocalFileStorage(string root) : IFileStorage
{
    public async Task<string> SaveAsync(byte[] data, string extension, CancellationToken ct)
    {
        Directory.CreateDirectory(root);
        var name = $"{Guid.NewGuid():N}{extension}"; // اسم من عندنا، مش من المستخدم
        await File.WriteAllBytesAsync(Path.Combine(root, name), data, ct);
        return name;
    }
}