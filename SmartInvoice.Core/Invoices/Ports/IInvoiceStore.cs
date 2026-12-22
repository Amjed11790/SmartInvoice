namespace SmartInvoice.Core.Invoices;

public interface IInvoiceStore
{
    Task<Invoice?> FindByHashAsync(string fileHash, CancellationToken ct);
    Task<Invoice?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Invoice>> ListAsync(CancellationToken ct);
    Task AddAsync(Invoice invoice, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);

    // نفس المورّد + نفس رقم الفاتورة (بعد التنظيف)، بس ملف مختلف
    Task<IReadOnlyList<Invoice>> FindPossibleDuplicatesAsync(
        string? supplierVatNumber, string? invoiceNumber, Guid? excludeId, CancellationToken ct);
}

