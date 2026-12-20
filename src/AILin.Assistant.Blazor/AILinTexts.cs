namespace AILin.Assistant.Blazor;

/// <summary>Texts of the chat. German and English are built in; pass your own for other languages.</summary>
public sealed record AILinTexts(
    string Open,
    string Close,
    string Placeholder,
    string Send,
    string Greeting,
    string Thinking,
    string Sources,
    string WithoutModel,
    string Failed,
    string Clear)
{
    public static readonly AILinTexts German = new(
        "AiLin fragen",
        "Schließen",
        "Frag mich etwas …",
        "Senden",
        "Hallo, ich bin AiLin. Frag mich, wo etwas liegt, wie etwas geht oder was gerade nicht funktioniert.",
        "AiLin denkt nach …",
        "Quellen",
        "Antwort aus der Hilfe (ohne KI-Modell).",
        "Das hat nicht geklappt. Bitte gleich nochmal versuchen.",
        "Neu beginnen");

    public static readonly AILinTexts English = new(
        "Ask AiLin",
        "Close",
        "Ask me something …",
        "Send",
        "Hi, I am AiLin. Ask me where something is, how something works or what is not working right now.",
        "AiLin is thinking …",
        "Sources",
        "Answer from the help (without an AI model).",
        "That did not work. Please try again.",
        "Start over");

    public static AILinTexts For(string language) => language == "de" ? German : English;
}
