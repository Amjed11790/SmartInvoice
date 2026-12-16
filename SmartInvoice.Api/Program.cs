using SmartInvoice.Agents;
using SmartInvoice.Core.Invoices;
using SmartInvoice.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddOptions<TaxOptions>()
    .BindConfiguration(TaxOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton(sp => sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<TaxOptions>>().Value);

builder.Services.AddScoped<InvoiceExtractor>();

var app = builder.Build();

// 1) من نص (الخطوة 2)
app.MapPost("/invoices/extract", async (InvoiceText body, InvoiceExtractor extractor, CancellationToken ct) =>
    Results.Ok(await extractor.ExtractAsync(body.Text, ct)));

// 2) من صورة أو PDF (الخطوة 3)
app.MapPost("/invoices/extract-file", async (IFormFile file, InvoiceExtractor extractor, CancellationToken ct) =>
{
    // فحص 1: قبل القراءة
    var error = InvoiceFileRules.Validate(file.Length, file.ContentType);
    if (error is not null) return Results.BadRequest(new { error });

    // القراءة
    using var ms = new MemoryStream();
    await file.CopyToAsync(ms, ct);
    var data = ms.ToArray();

    // فحص 2: المحتوى الحقيقي
    error = InvoiceFileRules.ValidateContent(data, file.ContentType);
    if (error is not null) return Results.BadRequest(new { error });

    // Claude
    return Results.Ok(await extractor.ExtractFromFileAsync(data, file.ContentType, ct));
})
.DisableAntiforgery();

app.Run();

record InvoiceText(string Text);