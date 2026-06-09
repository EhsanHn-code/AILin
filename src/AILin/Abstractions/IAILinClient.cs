namespace AILin.Abstractions;

public interface IAILinClient
{
    Task<AILinResponse> CompleteAsync(AILinRequest request, CancellationToken cancellationToken = default);

    Task<string> CompleteTextAsync(
        string prompt,
        string? systemPrompt = null,
        CancellationToken cancellationToken = default);
}
