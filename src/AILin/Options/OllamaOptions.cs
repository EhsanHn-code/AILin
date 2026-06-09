namespace AILin.Options;

public sealed class OllamaOptions
{
    public string BaseUrl { get; set; } = "http://localhost:11434";

    public string Model { get; set; } = "llama3.2";

    public string ChatEndpoint { get; set; } = "/api/chat";

    public double Temperature { get; set; } = 0.3;
}
