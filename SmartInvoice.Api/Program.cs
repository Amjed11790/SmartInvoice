using SmartInvoice.Agents;
using SmartInvoice.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<InvoiceExtractor>();

var app = builder.Build();

app.MapPost("/invoices/extract",
    async (InvoiceText body, InvoiceExtractor extractor, CancellationToken ct) =>
        Results.Ok(await extractor.ExtractAsync(body.Text, ct)));

app.Run();

record InvoiceText(string Text);