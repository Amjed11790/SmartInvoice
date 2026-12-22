using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using SmartInvoice.Agents;
using SmartInvoice.Api.Endpoints;
using SmartInvoice.Core.Invoices;
using SmartInvoice.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// البنية التحتية: Claude + SQLite + الملفات
builder.Services.AddInfrastructure(builder.Configuration);

// الضرايب
builder.Services.AddOptions<TaxOptions>()
    .BindConfiguration(TaxOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<TaxOptions>>().Value);

// الـ use cases
builder.Services.AddScoped<InvoiceExtractor>();
builder.Services.AddScoped<InvoiceIntakeService>();

// "NeedsReview" بدل 0 في الـ JSON
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.MapInvoiceEndpoints();

app.Run();