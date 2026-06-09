namespace AILin.Options;

public sealed class OpenAICompatibleOptions
{
    public string BaseUrl { get; set; } = "";

    public string ApiKey { get; set; } = "";

    public string Model { get; set; } = "";

    public string ChatCompletionsEndpoint { get; set; } = "/v1/chat/completions";

    public double Temperature { get; set; } = 0.3;
}
