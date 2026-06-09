namespace AILin.Options;

public sealed class AILinOptions
{
    public string DefaultProvider { get; set; } = AILinProviderNames.Ollama;

    public OllamaOptions Ollama { get; set; } = new();

    public OpenAICompatibleOptions OpenAICompatible { get; set; } = new();
}
