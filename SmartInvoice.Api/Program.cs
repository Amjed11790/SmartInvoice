using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using SmartInvoice.Agents;
using SmartInvoice.Core.Invoices;
using SmartInvoice.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddOptions<TaxOptions>()
    .BindConfiguration(TaxOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<TaxOptions>>().Value);

builder.Services.AddScoped<InvoiceExtractor>();
builder.Services.AddScoped<InvoiceIntakeService>();

// "NeedsReview" بدل 0 في الـ JSON
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

// 1) من نص (تجربة فقط، ما بيتحفظش)
app.MapPost("/invoices/extract", async (InvoiceText body, InvoiceExtractor extractor, CancellationToken ct) =>
    Results.Ok(await extractor.ExtractAsync(body.Text, ct)));

// 2) رفع ملف: فحص ثم استخراج ثم حفظ
app.MapPost("/invoices/extract-file", async (IFormFile file, InvoiceIntakeService intake, CancellationToken ct) =>
{
    var error = InvoiceFileRules.Validate(file.Length, file.ContentType);
    if (error is not null) return Results.BadRequest(new { error });

    using var ms = new MemoryStream();
    await file.CopyToAsync(ms, ct);
    var data = ms.ToArray();

    error = InvoiceFileRules.ValidateContent(data, file.ContentType);
    if (error is not null) return Results.BadRequest(new { error });

    var result = await intake.ProcessAsync(file.FileName, file.ContentType, data, ct);
    return Results.Ok(ToDto(result.Invoice, result.IsDuplicate));
})
.DisableAntiforgery();

// 3) قائمة الفواتير
app.MapGet("/invoices", async (IInvoiceStore store, CancellationToken ct) =>
    (await store.ListAsync(ct)).Select(i => ToDto(i, false)));

// 4) فاتورة واحدة
app.MapGet("/invoices/{id:guid}", async (Guid id, IInvoiceStore store, CancellationToken ct) =>
    await store.GetAsync(id, ct) is { } i ? Results.Ok(ToDto(i, false)) : Results.NotFound());

app.Run();

// ما نرجّعش StoredPath ولا FileHash للعميل
static object ToDto(Invoice i, bool duplicate) => new
{
    i.Id,
    i.Status,
    duplicate,
    i.FileName,
    i.InvoiceNumber,
    i.IssueDate,
    i.SupplierName,
    i.SupplierVatNumber,
    i.Subtotal,
    i.VatAmount,
    i.Total,
    i.VatRateUsed,
    i.Errors,
    i.CreatedAt
};

record InvoiceText(string Text);