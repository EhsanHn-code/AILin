using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AILin.Abstractions;
using AILin.Options;
using Microsoft.Extensions.Options;

namespace AILin.Providers.Ollama;

public sealed class OllamaProvider : IAILinProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly IHttpClientFactory httpClientFactory;
    private readonly OllamaOptions options;

    public OllamaProvider(IHttpClientFactory httpClientFactory, IOptions<AILinOptions> options)
    {
        this.httpClientFactory = httpClientFactory;
        this.options = options.Value.Ollama;
    }

    public string Name => AILinProviderNames.Ollama;

    public async Task<AILinResponse> CompleteAsync(AILinRequest request, CancellationToken cancellationToken = default)
    {
        var model = request.Model ?? options.Model;
        var endpoint = BuildUri(options.BaseUrl, options.ChatEndpoint);
        var payload = new OllamaChatRequest(
            model,
            request.Messages.Select(x => new OllamaMessage(x.Role, x.Content)).ToArray(),
            Stream: false,
            Options: new OllamaRequestOptions(
                request.Temperature ?? options.Temperature,
                request.MaxOutputTokens));

        var client = httpClientFactory.CreateClient();
        using var response = await client.PostAsJsonAsync(endpoint, payload, JsonOptions, cancellationToken);
        var raw = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Ollama request failed with {(int)response.StatusCode} {response.ReasonPhrase}: {raw}");
        }

        var result = JsonSerializer.Deserialize<OllamaChatResponse>(raw, JsonOptions)
            ?? throw new InvalidOperationException("Ollama returned an empty response.");

        return new AILinResponse(
            result.Message?.Content ?? "",
            Name,
            result.Model ?? model,
            RawResponse: raw);
    }

    private static Uri BuildUri(string baseUrl, string endpoint)
    {
        var normalizedBase = baseUrl.EndsWith('/') ? baseUrl : baseUrl + "/";
        var normalizedEndpoint = endpoint.TrimStart('/');

        return new Uri(new Uri(normalizedBase), normalizedEndpoint);
    }

    private sealed record OllamaChatRequest(
        string Model,
        IReadOnlyList<OllamaMessage> Messages,
        bool Stream,
        OllamaRequestOptions Options);

    private sealed record OllamaMessage(string Role, string Content);

    private sealed record OllamaRequestOptions(
        [property: JsonPropertyName("temperature")] double Temperature,
        [property: JsonPropertyName("num_predict")] int? NumPredict);

    private sealed record OllamaChatResponse(
        string? Model,
        OllamaMessage? Message);
}
