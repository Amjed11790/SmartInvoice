using Microsoft.EntityFrameworkCore;
using SmartInvoice.Core.Invoices;

namespace SmartInvoice.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<TaxRate> TaxRates => Set<TaxRate>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Invoice>(e =>
        {
            e.Property(i => i.FileHash).HasMaxLength(64);
            e.HasIndex(i => i.FileHash).IsUnique();          // منع التكرار على مستوى الداتابيز
            e.Property(i => i.Status).HasConversion<string>(); // تتحفظ "Approved" مش 2
                                                               // SQLite ما بيحفظش نوع التوقيت: نرجّعه UTC صراحة
            e.Property(i => i.CreatedAt).HasConversion(
                v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            e.Property(i => i.ReviewedAt).HasConversion(
                v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
        });

        b.Entity<TaxRate>(e =>
        {
            e.HasIndex(r => new { r.CountryCode, r.EffectiveFrom }).IsUnique();
            e.HasData(
                new TaxRate { Id = 1, CountryCode = "SA", Rate = 0.05m, EffectiveFrom = new(2018, 1, 1) },
                new TaxRate { Id = 2, CountryCode = "SA", Rate = 0.15m, EffectiveFrom = new(2020, 7, 1) },
                new TaxRate { Id = 3, CountryCode = "AE", Rate = 0.05m, EffectiveFrom = new(2018, 1, 1) });
        });
    }
}