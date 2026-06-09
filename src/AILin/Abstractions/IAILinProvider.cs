namespace AILin.Abstractions;

public interface IAILinProvider
{
    string Name { get; }

    Task<AILinResponse> CompleteAsync(AILinRequest request, CancellationToken cancellationToken = default);
}
