namespace AILin;

public sealed record AILinMessage(string Role, string Content)
{
    public static AILinMessage System(string content) => new("system", content);

    public static AILinMessage User(string content) => new("user", content);

    public static AILinMessage Assistant(string content) => new("assistant", content);
}
