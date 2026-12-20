using System.Text;
using AILin.Abstractions;
using AILin.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AILin.Assistant;

public sealed class AssistantOptions
{
    /// <summary>Name the assistant uses for itself.</summary>
    public string Name { get; set; } = "AiLin";

    /// <summary>What the application is, for the model, for example "das Admin-Portal der Dating-App Gilas".</summary>
    public string Application { get; set; } = "this application";

    /// <summary>Extra rules for the model (tone, what not to do).</summary>
    public string? Instructions { get; set; }

    /// <summary>Use the model. Off: answers come from the search only.</summary>
    public bool UseModel { get; set; } = true;

    /// <summary>How many knowledge entries go to the model (or are shown without a model).</summary>
    public int MaxSources { get; set; } = 5;

    /// <summary>How many earlier messages of the conversation go to the model.</summary>
    public int MaxHistory { get; set; } = 8;

    public int MaxOutputTokens { get; set; } = 600;

    public double Temperature { get; set; } = 0.2;
}

public sealed record AssistantSource(string Title, string? Link);

/// <param name="UsedModel">False when the answer comes from the search (no model set up, or it failed).</param>
public sealed record AssistantAnswer(string Text, IReadOnlyList<AssistantSource> Sources, bool UsedModel);

public interface IAILinAssistant
{
    /// <summary>True when a model is set up; otherwise answers come from the search.</summary>
    bool ModelAvailable { get; }

    Task<AssistantAnswer> AskAsync(
        string question,
        AssistantContext context,
        IReadOnlyList<AILinMessage>? history = null,
        CancellationToken cancellationToken = default);

    /// <summary>Live facts, for example to show a hint before anyone asks.</summary>
    Task<IReadOnlyList<AssistantFact>> GetFactsAsync(AssistantContext context, CancellationToken cancellationToken = default);
}

/// <summary>
/// Answers questions about an application. It gives the model only the knowledge and facts that
/// match the question (never the whole database), and answers from the search alone when no model
/// is set up or the model fails.
/// </summary>
public sealed class AILinAssistant : IAILinAssistant
{
    private readonly IAILinClient _client;
    private readonly AILinOptions _aiOptions;
    private readonly AssistantOptions _options;
    private readonly IEnumerable<IAssistantKnowledgeSource> _knowledge;
    private readonly IEnumerable<IAssistantFactSource> _facts;
    private readonly ILogger<AILinAssistant> _logger;

    public AILinAssistant(
        IAILinClient client,
        IOptions<AILinOptions> aiOptions,
        IOptions<AssistantOptions> options,
        IEnumerable<IAssistantKnowledgeSource> knowledge,
        IEnumerable<IAssistantFactSource> facts,
        ILogger<AILinAssistant> logger)
    {
        _client = client;
        _aiOptions = aiOptions.Value;
        _options = options.Value;
        _knowledge = knowledge;
        _facts = facts;
        _logger = logger;
    }

    public bool ModelAvailable => _options.UseModel && ProviderConfigured(_aiOptions);

    /// <summary>A provider counts as set up when the settings it needs are filled in.</summary>
    public static bool ProviderConfigured(AILinOptions options) => options.DefaultProvider switch
    {
        var p when string.Equals(p, AILinProviderNames.OpenAICompatible, StringComparison.OrdinalIgnoreCase) =>
            !string.IsNullOrWhiteSpace(options.OpenAICompatible.BaseUrl) &&
            !string.IsNullOrWhiteSpace(options.OpenAICompatible.ApiKey) &&
            !string.IsNullOrWhiteSpace(options.OpenAICompatible.Model),
        var p when string.Equals(p, AILinProviderNames.Ollama, StringComparison.OrdinalIgnoreCase) =>
            !string.IsNullOrWhiteSpace(options.Ollama.BaseUrl) && !string.IsNullOrWhiteSpace(options.Ollama.Model),
        _ => false
    };

    public async Task<IReadOnlyList<AssistantFact>> GetFactsAsync(AssistantContext context, CancellationToken cancellationToken = default)
    {
        var facts = new List<AssistantFact>();

        foreach (var source in _facts)
        {
            try
            {
                facts.AddRange(await source.GetFactsAsync(context, cancellationToken));
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogWarning(exception, "AiLin fact source {Source} failed.", source.GetType().Name);
            }
        }

        return facts;
    }

    public async Task<AssistantAnswer> AskAsync(
        string question,
        AssistantContext context,
        IReadOnlyList<AILinMessage>? history = null,
        CancellationToken cancellationToken = default)
    {
        question = question.Trim();
        var knowledge = new List<AssistantKnowledge>();

        foreach (var source in _knowledge)
        {
            knowledge.AddRange(await source.GetKnowledgeAsync(context, cancellationToken));
        }

        var facts = await GetFactsAsync(context, cancellationToken);
        var hits = AssistantSearch.Search(question, knowledge, _options.MaxSources);

        // The current page helps when the question is vague ("was mache ich hier?").
        if (context.CurrentPage is { } page && hits.Count < _options.MaxSources &&
            knowledge.FirstOrDefault(k => k.Link is not null && PageMatches(page, k.Link)) is { } here &&
            hits.All(h => h.Knowledge.Id != here.Id))
        {
            hits = [.. hits, (here, 0.1)];
        }

        var sources = hits.Select(h => new AssistantSource(h.Knowledge.Title, h.Knowledge.Link)).ToList();

        if (ModelAvailable)
        {
            try
            {
                var messages = new List<AILinMessage> { AILinMessage.System(SystemPrompt(context, hits.Select(h => h.Knowledge).ToList(), facts)) };
                messages.AddRange((history ?? []).TakeLast(_options.MaxHistory));
                messages.Add(AILinMessage.User(question));

                var response = await _client.CompleteAsync(
                    new AILinRequest(messages, Temperature: _options.Temperature, MaxOutputTokens: _options.MaxOutputTokens),
                    cancellationToken);

                if (!string.IsNullOrWhiteSpace(response.Text))
                {
                    return new AssistantAnswer(response.Text.Trim(), sources, true);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogWarning(exception, "AiLin model failed, answering from the search.");
            }
        }

        return new AssistantAnswer(SearchAnswer(context, hits.Select(h => h.Knowledge).ToList(), facts, question), sources, false);
    }

    private static bool PageMatches(string page, string link)
    {
        var path = page.Split('?')[0].TrimEnd('/');
        var target = link.Split('?')[0].TrimEnd('/');
        return target.Length > 0 && (path == target || path.StartsWith(target + "/", StringComparison.OrdinalIgnoreCase));
    }

    private string SystemPrompt(AssistantContext context, IReadOnlyList<AssistantKnowledge> knowledge, IReadOnlyList<AssistantFact> facts)
    {
        var language = context.Language == "de" ? "German" : context.Language == "en" ? "English" : context.Language;
        var builder = new StringBuilder();
        builder.AppendLine($"You are {_options.Name}, the helpful assistant of {_options.Application}.");
        builder.AppendLine($"Always answer in {language}, short and clear, in plain words. Use Markdown lists only when they help.");
        builder.AppendLine("Answer only from the knowledge and facts below. If they do not answer the question, say so and point to the closest page. Never invent pages, buttons or settings.");
        builder.AppendLine("When you mention a page, write it as a Markdown link with its path, for example [Billing](/billing).");

        if (!string.IsNullOrWhiteSpace(_options.Instructions))
        {
            builder.AppendLine(_options.Instructions);
        }

        builder.AppendLine();
        builder.AppendLine($"The person has these roles: {(context.Roles.Count == 0 ? "none" : string.Join(", ", context.Roles))}.");
        if (context.CurrentPage is not null)
        {
            builder.AppendLine($"The person is on the page {context.CurrentPage}.");
        }

        if (facts.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine("Facts right now:");
            foreach (var fact in facts)
            {
                builder.AppendLine($"- [{fact.Severity}] {fact.Text}{(fact.Link is null ? "" : $" ({fact.Link})")}");
            }
        }

        builder.AppendLine();
        builder.AppendLine("Knowledge:");
        foreach (var entry in knowledge)
        {
            builder.AppendLine($"## {entry.Title}{(entry.Link is null ? "" : $" ({entry.Link})")}");
            builder.AppendLine(entry.Content.Trim());
            builder.AppendLine();
        }

        return builder.ToString();
    }

    private static string SearchAnswer(AssistantContext context, IReadOnlyList<AssistantKnowledge> knowledge, IReadOnlyList<AssistantFact> facts, string question)
    {
        var german = context.Language == "de";
        var builder = new StringBuilder();

        var problems = facts.Where(f => f.Severity is "warning" or "error").ToList();
        var asksAboutProblems = AssistantSearch.Words(question).Any(w => w is "fehl" or "problem" or "funktioniert" or "geht" or "kaputt" or "error" or "broken" or "work" or "fail");
        if (problems.Count > 0 && (asksAboutProblems || knowledge.Count == 0))
        {
            builder.AppendLine(german ? "Gerade gibt es diese Probleme:" : "These problems exist right now:");
            foreach (var fact in problems)
            {
                builder.AppendLine(fact.Link is null ? $"- {fact.Text}" : $"- [{fact.Text}]({fact.Link})");
            }

            builder.AppendLine();
        }

        if (knowledge.Count == 0)
        {
            if (builder.Length == 0)
            {
                builder.Append(german
                    ? "Dazu habe ich nichts gefunden. Versuch es mit einem anderen Wort, zum Beispiel dem Namen einer Seite."
                    : "I found nothing about that. Try another word, for example the name of a page.");
            }

            return builder.ToString().Trim();
        }

        builder.AppendLine(german ? "Das habe ich dazu gefunden:" : "This is what I found:");
        builder.AppendLine();
        foreach (var entry in knowledge.Take(3))
        {
            builder.AppendLine(entry.Link is null ? $"**{entry.Title}**" : $"**[{entry.Title}]({entry.Link})**");
            builder.AppendLine(FirstSentences(entry.Content, 2));
            builder.AppendLine();
        }

        return builder.ToString().Trim();
    }

    private static string FirstSentences(string text, int count)
    {
        var plain = text.Replace("\r", "").Replace("\n", " ").Trim();
        var end = 0;

        for (var i = 0; i < count; i++)
        {
            var next = plain.IndexOfAny(['.', '!', '?'], end);
            if (next < 0)
            {
                return plain;
            }

            end = next + 1;
        }

        return plain[..end];
    }
}
