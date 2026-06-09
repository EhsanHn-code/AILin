namespace AILin;

public sealed record AILinResponse(
    string Text,
    string Provider,
    string Model,
    AILinUsage? Usage = null,
    string? RawResponse = null);
