namespace AILin;

public sealed record AILinRequest(
    IReadOnlyList<AILinMessage> Messages,
    string? Provider = null,
    string? Model = null,
    double? Temperature = null,
    int? MaxOutputTokens = null);
