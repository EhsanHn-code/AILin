using AILin.Abstractions;
using AILin.Options;
using Microsoft.Extensions.Options;

namespace AILin;

public sealed class AILinClient : IAILinClient
{
    private readonly IReadOnlyDictionary<string, IAILinProvider> providers;
    private readonly AILinOptions options;

    public AILinClient(IEnumerable<IAILinProvider> providers, IOptions<AILinOptions> options)
    {
        this.providers = providers.ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);
        this.options = options.Value;
    }

    public Task<AILinResponse> CompleteAsync(AILinRequest request, CancellationToken cancellationToken = default)
    {
        var providerName = string.IsNullOrWhiteSpace(request.Provider)
            ? options.DefaultProvider
            : request.Provider;

        if (!providers.TryGetValue(providerName, out var provider))
        {
            var available = string.Join(", ", providers.Keys.Order(StringComparer.OrdinalIgnoreCase));
            throw new InvalidOperationException(
                $"AILin provider '{providerName}' is not registered. Available providers: {available}.");
        }

        return provider.CompleteAsync(request, cancellationToken);
    }

    public async Task<string> CompleteTextAsync(
        string prompt,
        string? systemPrompt = null,
        CancellationToken cancellationToken = default)
    {
        var messages = new List<AILinMessage>();

        if (!string.IsNullOrWhiteSpace(systemPrompt))
        {
            messages.Add(AILinMessage.System(systemPrompt));
        }

        messages.Add(AILinMessage.User(prompt));

        var response = await CompleteAsync(new AILinRequest(messages), cancellationToken);
        return response.Text;
    }
}
