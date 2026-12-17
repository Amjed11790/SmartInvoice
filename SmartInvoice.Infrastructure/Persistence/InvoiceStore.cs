using Microsoft.EntityFrameworkCore;
using SmartInvoice.Core.Invoices;
using SmartInvoice.Core.Invoices.Interfaces__Ports_;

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