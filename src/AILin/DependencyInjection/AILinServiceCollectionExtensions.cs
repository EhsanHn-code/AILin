using AILin.Abstractions;
using AILin.Options;
using AILin.Providers.Ollama;
using AILin.Providers.OpenAICompatible;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AILin.DependencyInjection;

public static class AILinServiceCollectionExtensions
{
    public static IServiceCollection AddAILin(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<AILinOptions>(configuration.GetSection("AILin"));
        return services.AddAILinCore();
    }

    public static IServiceCollection AddAILin(
        this IServiceCollection services,
        Action<AILinOptions> configure)
    {
        services.Configure(configure);
        return services.AddAILinCore();
    }

    private static IServiceCollection AddAILinCore(this IServiceCollection services)
    {
        services.AddHttpClient();
        services.AddScoped<IAILinClient, AILinClient>();
        services.AddScoped<IAILinProvider, OllamaProvider>();
        services.AddScoped<IAILinProvider, OpenAICompatibleProvider>();

        return services;
    }
}
