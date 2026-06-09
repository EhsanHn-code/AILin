using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AILin.Abstractions;
using AILin.Options;
using Microsoft.Extensions.Options;

namespace AILin.Providers.OpenAICompatible;

public sealed class OpenAICompatibleProvider : IAILinProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly IHttpClientFactory httpClientFactory;
    private readonly OpenAICompatibleOptions options;

    public OpenAICompatibleProvider(IHttpClientFactory httpClientFactory, IOptions<AILinOptions> options)
    {
        this.httpClientFactory = httpClientFactory;
        this.options = options.Value.OpenAICompatible;
    }

    public string Name => AILinProviderNames.OpenAICompatible;

    public async Task<AILinResponse> CompleteAsync(AILinRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(options.BaseUrl))
        {
            throw new InvalidOperationException("AILin:OpenAICompatible:BaseUrl is required.");
        }

        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException("AILin:OpenAICompatible:ApiKey is required.");
        }

        var model = request.Model ?? options.Model;
        if (string.IsNullOrWhiteSpace(model))
        {
            throw new InvalidOperationException("AILin:OpenAICompatible:Model is required.");
        }

        var endpoint = BuildUri(options.BaseUrl, options.ChatCompletionsEndpoint);
        var payload = new OpenAICompatibleChatRequest(
            model,
            request.Messages.Select(x => new OpenAICompatibleMessage(x.Role, x.Content)).ToArray(),
            request.Temperature ?? options.Temperature,
            request.MaxOutputTokens);

        var client = httpClientFactory.CreateClient();
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(payload, options: JsonOptions)
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);

        using var response = await client.SendAsync(httpRequest, cancellationToken);
        var raw = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"OpenAI-compatible request failed with {(int)response.StatusCode} {response.ReasonPhrase}: {raw}");
        }

        var result = JsonSerializer.Deserialize<OpenAICompatibleChatResponse>(raw, JsonOptions)
            ?? throw new InvalidOperationException("OpenAI-compatible provider returned an empty response.");

        var text = result.Choices.FirstOrDefault()?.Message?.Content ?? "";

        return new AILinResponse(
            text,
            Name,
            result.Model ?? model,
            new AILinUsage(
                result.Usage?.PromptTokens,
                result.Usage?.CompletionTokens,
                result.Usage?.TotalTokens),
            raw);
    }

    private static Uri BuildUri(string baseUrl, string endpoint)
    {
        var normalizedBase = baseUrl.EndsWith('/') ? baseUrl : baseUrl + "/";
        var normalizedEndpoint = endpoint.TrimStart('/');

        return new Uri(new Uri(normalizedBase), normalizedEndpoint);
    }

    private sealed record OpenAICompatibleChatRequest(
        string Model,
        IReadOnlyList<OpenAICompatibleMessage> Messages,
        double Temperature,
        [property: JsonPropertyName("max_tokens")] int? MaxTokens);

    private sealed record OpenAICompatibleMessage(string Role, string Content);

    private sealed record OpenAICompatibleChatResponse(
        string? Model,
        IReadOnlyList<OpenAICompatibleChoice> Choices,
        OpenAICompatibleUsage? Usage);

    private sealed record OpenAICompatibleChoice(OpenAICompatibleMessage? Message);

    private sealed record OpenAICompatibleUsage(
        [property: JsonPropertyName("prompt_tokens")] int? PromptTokens,
        [property: JsonPropertyName("completion_tokens")] int? CompletionTokens,
        [property: JsonPropertyName("total_tokens")] int? TotalTokens);
}
