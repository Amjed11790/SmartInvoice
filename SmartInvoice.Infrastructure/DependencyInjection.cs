using Anthropic;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SmartInvoice.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var apiKey = config["Anthropic:ApiKey"]
            ?? throw new InvalidOperationException(
                "Anthropic:ApiKey مش موجود. ضيفه من Manage User Secrets.");

        var model = config["AI:Model"] ?? "claude-haiku-4-5";

        services.AddChatClient(_ =>
            new AnthropicClient { ApiKey = apiKey }.AsIChatClient(model));

        return services;
    }
}