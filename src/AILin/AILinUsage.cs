namespace AILin;

public sealed record AILinUsage(
    int? InputTokens = null,
    int? OutputTokens = null,
    int? TotalTokens = null);
