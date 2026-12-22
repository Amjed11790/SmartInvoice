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
    public Stream OpenRead(string storedPath) =>
    // GetFileName: حتى لو المسار في الداتابيز اتلعب فيه، ما نطلعش برّه root
    File.OpenRead(Path.Combine(root, Path.GetFileName(storedPath)));
}