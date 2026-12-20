using AILin.Abstractions;
using AILin.Assistant;
using AILin.Assistant.Blazor;
using AILin.Options;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AILin.Tests;

public sealed class AssistantTests
{
    private static readonly AssistantKnowledge[] Knowledge =
    [
        new("billing", "Abrechnung", "Abos und Zahlungen der Mitglieder ansehen. Erstattungen laufen über Stripe.", "/billing", ["Rechnung", "payments"]),
        new("map", "Weltkarte", "Zeigt, wie viele Mitglieder in welchem Land sind und wer online ist.", "/map", ["Karte", "world"]),
        new("photos", "Fotos prüfen", "Neue Fotos freigeben oder ablehnen.", "/moderation/photos")
    ];

    private static readonly AssistantContext German = new("de", ["Support"], "/");

    [Fact]
    public void Search_Finds_By_Title_Keyword_And_Umlaut()
    {
        Assert.Equal("billing", AssistantSearch.Search("Wo sehe ich Zahlungen?", Knowledge, 3)[0].Knowledge.Id);
        Assert.Equal("billing", AssistantSearch.Search("rechnungen", Knowledge, 3)[0].Knowledge.Id);
        Assert.Equal("map", AssistantSearch.Search("Where is the world map", Knowledge, 3)[0].Knowledge.Id);
        Assert.Equal("photos", AssistantSearch.Search("foto prufen", Knowledge, 3)[0].Knowledge.Id);
        Assert.Empty(AssistantSearch.Search("wo ist das", Knowledge, 3));
    }

    [Fact]
    public async Task Without_Model_Answers_From_Search_With_Problems()
    {
        var assistant = Create(new AILinOptions { DefaultProvider = AILinProviderNames.OpenAICompatible }, new FakeClient("unused"),
            new AssistantFact("E-Mail-Versand nicht erreichbar", "error", "/system"));

        Assert.False(assistant.ModelAvailable);

        var answer = await assistant.AskAsync("Was funktioniert nicht?", German);
        Assert.False(answer.UsedModel);
        Assert.Contains("E-Mail-Versand nicht erreichbar", answer.Text);

        var billing = await assistant.AskAsync("Wo finde ich Zahlungen?", German);
        Assert.Contains("[Abrechnung](/billing)", billing.Text);
        Assert.Equal("/billing", billing.Sources[0].Link);
    }

    [Fact]
    public async Task With_Model_Sends_Only_Matching_Knowledge_And_Falls_Back_On_Error()
    {
        var options = new AILinOptions
        {
            DefaultProvider = AILinProviderNames.OpenAICompatible,
            OpenAICompatible = new OpenAICompatibleOptions { BaseUrl = "https://example.test", ApiKey = "key", Model = "m" }
        };
        var client = new FakeClient("Unter [Abrechnung](/billing).");
        var assistant = Create(options, client);

        var answer = await assistant.AskAsync("Wo sehe ich Zahlungen?", German, [AILinMessage.User("Hallo"), AILinMessage.Assistant("Hi")]);
        Assert.True(answer.UsedModel);
        Assert.Equal("Unter [Abrechnung](/billing).", answer.Text);

        var request = Assert.Single(client.Requests);
        Assert.Equal(4, request.Messages.Count);
        Assert.Contains("Abrechnung", request.Messages[0].Content);
        Assert.DoesNotContain("Weltkarte", request.Messages[0].Content);
        Assert.Contains("German", request.Messages[0].Content);

        var failing = Create(options, new FakeClient(null));
        var fallback = await failing.AskAsync("Wo sehe ich Zahlungen?", German);
        Assert.False(fallback.UsedModel);
        Assert.Contains("Abrechnung", fallback.Text);
    }

    [Fact]
    public void Markdown_Is_Encoded_And_Links_Are_Safe()
    {
        var html = SimpleMarkdown.ToHtml("**Hallo** <script>\n- [Seite](/billing)\n- [böse](javascript:alert(1))");
        Assert.Contains("<strong>Hallo</strong> &lt;script&gt;", html);
        Assert.Contains("<a href=\"/billing\">Seite</a>", html);
        Assert.DoesNotContain("javascript", html);
        Assert.Contains("<ul>", html);
    }

    private static AILinAssistant Create(AILinOptions ai, IAILinClient client, params AssistantFact[] facts) =>
        new(
            client,
            Microsoft.Extensions.Options.Options.Create(ai),
            Microsoft.Extensions.Options.Options.Create(new AssistantOptions { Application = "Test" }),
            [new StaticKnowledgeSource(Knowledge)],
            [new FactSource(facts)],
            NullLogger<AILinAssistant>.Instance);

    private sealed class FactSource(IReadOnlyList<AssistantFact> facts) : IAssistantFactSource
    {
        public Task<IReadOnlyList<AssistantFact>> GetFactsAsync(AssistantContext context, CancellationToken cancellationToken = default) =>
            Task.FromResult(facts);
    }

    private sealed class FakeClient(string? answer) : IAILinClient
    {
        public List<AILinRequest> Requests { get; } = [];

        public Task<AILinResponse> CompleteAsync(AILinRequest request, CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            return answer is null
                ? throw new HttpRequestException("down")
                : Task.FromResult(new AILinResponse(answer, "fake", "m"));
        }

        public Task<string> CompleteTextAsync(string prompt, string? systemPrompt = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(answer ?? "");
    }
}
