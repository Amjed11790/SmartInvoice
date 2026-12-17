using Anthropic;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SmartInvoice.Core.Invoices;
using SmartInvoice.Core.Invoices.Interfaces__Ports_;
using SmartInvoice.Infrastructure.Persistence;

namespace SmartInvoice.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // AI
        var apiKey = config["Anthropic:ApiKey"]
            ?? throw new InvalidOperationException(
                "Anthropic:ApiKey مش موجود. ضيفه من Manage User Secrets.");

        var model = config["AI:Model"] ?? "claude-haiku-4-5";

        services.AddChatClient(_ =>
            new AnthropicClient { ApiKey = apiKey }.AsIChatClient(model));

        // Database
        services.AddDbContext<AppDbContext>(o =>
            o.UseSqlite(config.GetConnectionString("Default")
                ?? throw new InvalidOperationException("ConnectionStrings:Default مش موجود")));

        services.AddScoped<IInvoiceStore, InvoiceStore>();
        services.AddScoped<ITaxRateProvider, TaxRateProvider>();
        services.AddSingleton<IFileStorage>(new LocalFileStorage(config["Storage:Root"] ?? "uploads"));

        return services;
    }
}