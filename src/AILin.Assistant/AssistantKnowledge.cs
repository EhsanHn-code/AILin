namespace AILin.Assistant;

/// <summary>
/// One piece of knowledge the assistant may use: a help text about a page, a feature or a rule.
/// </summary>
/// <param name="Id">Stable key, for example "billing".</param>
/// <param name="Title">Short title shown as a source, for example "Abrechnung".</param>
/// <param name="Content">The help text. Plain text or Markdown.</param>
/// <param name="Link">Where it is in the application, for example "/billing". Optional.</param>
/// <param name="Keywords">Extra words people may search for (synonyms, other languages).</param>
public sealed record AssistantKnowledge(
    string Id,
    string Title,
    string Content,
    string? Link = null,
    IReadOnlyList<string>? Keywords = null);

/// <summary>A fact that is true right now, for example "E-Mail-Versand nicht erreichbar".</summary>
/// <param name="Severity">info, warning or error.</param>
public sealed record AssistantFact(string Text, string Severity = "info", string? Link = null);

/// <summary>Provides the knowledge, for example from embedded Markdown files or a database.</summary>
public interface IAssistantKnowledgeSource
{
    Task<IReadOnlyList<AssistantKnowledge>> GetKnowledgeAsync(AssistantContext context, CancellationToken cancellationToken = default);
}

/// <summary>Provides live facts at the moment of the question (status, open tasks, the user's rights).</summary>
public interface IAssistantFactSource
{
    Task<IReadOnlyList<AssistantFact>> GetFactsAsync(AssistantContext context, CancellationToken cancellationToken = default);
}

/// <summary>Who asks and where: lets sources hide what the person may not use.</summary>
/// <param name="Language">Two-letter language of the answer, for example "de" or "en".</param>
/// <param name="Roles">Roles of the person asking.</param>
/// <param name="CurrentPage">The page the person is on, for example "/billing".</param>
/// <param name="Items">Anything else an application wants to pass to its sources.</param>
public sealed record AssistantContext(
    string Language,
    IReadOnlyCollection<string> Roles,
    string? CurrentPage = null,
    IReadOnlyDictionary<string, string>? Items = null);

/// <summary>Knowledge given directly in code.</summary>
public sealed class StaticKnowledgeSource(IEnumerable<AssistantKnowledge> knowledge) : IAssistantKnowledgeSource
{
    private readonly IReadOnlyList<AssistantKnowledge> _knowledge = knowledge.ToList();

    public Task<IReadOnlyList<AssistantKnowledge>> GetKnowledgeAsync(AssistantContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(_knowledge);
}
