using Microsoft.EntityFrameworkCore;
using SmartInvoice.Core.Invoices;

namespace SmartInvoice.Infrastructure.Persistence;

internal sealed class InvoiceStore(AppDbContext db) : IInvoiceStore
{
    public Task<Invoice?> FindByHashAsync(string fileHash, CancellationToken ct) =>
        db.Invoices.FirstOrDefaultAsync(i => i.FileHash == fileHash, ct);

    public Task<Invoice?> GetAsync(Guid id, CancellationToken ct) =>
        db.Invoices.FirstOrDefaultAsync(i => i.Id == id, ct);

    public async Task<IReadOnlyList<Invoice>> ListAsync(CancellationToken ct) =>
        await db.Invoices.OrderByDescending(i => i.CreatedAt).ToListAsync(ct);

    public async Task AddAsync(Invoice invoice, CancellationToken ct) =>
        await db.Invoices.AddAsync(invoice, ct);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    public async Task<IReadOnlyList<Invoice>> FindPossibleDuplicatesAsync(
    string? supplierVatNumber, string? invoiceNumber, Guid? excludeId, CancellationToken ct)
    {
        if (supplierVatNumber is null || invoiceNumber is null) return [];

        var key = Invoice.NormalizeNumber(invoiceNumber);

        var sameSupplier = await db.Invoices
            .Where(i => i.SupplierVatNumber == supplierVatNumber && i.Id != excludeId)
            .ToListAsync(ct);

        return sameSupplier.Where(i => Invoice.NormalizeNumber(i.InvoiceNumber) == key).ToList();
    }
}

internal sealed class TaxRateProvider(AppDbContext db) : ITaxRateProvider
{
    public Task<decimal?> GetRateAsync(string countryCode, DateOnly date, CancellationToken ct) =>
        db.TaxRates
            .Where(r => r.CountryCode == countryCode && r.EffectiveFrom <= date)
            .OrderByDescending(r => r.EffectiveFrom)
            .Select(r => (decimal?)r.Rate)
            .FirstOrDefaultAsync(ct);
}