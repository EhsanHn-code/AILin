using AILin.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AILin.Assistant;

public static class AssistantServiceCollectionExtensions
{
    /// <summary>
    /// Adds AILin (section "AILin") and the assistant (section "AILin:Assistant").
    /// Add knowledge with <see cref="AddAssistantKnowledge"/> and live facts with an <see cref="IAssistantFactSource"/>.
    /// </summary>
    public static IServiceCollection AddAILinAssistant(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAILin(configuration);
        services.Configure<AssistantOptions>(configuration.GetSection("AILin:Assistant"));
        services.TryAddScoped<IAILinAssistant, AILinAssistant>();
        return services;
    }

    public static IServiceCollection AddAssistantKnowledge(this IServiceCollection services, IEnumerable<AssistantKnowledge> knowledge)
    {
        var list = knowledge.ToList();
        services.AddSingleton<IAssistantKnowledgeSource>(new StaticKnowledgeSource(list));
        return services;
    }
}
