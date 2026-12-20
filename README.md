# AILin

Provider-unabhaengige .NET-Library fuer AI-Textfunktionen.

## Ziele

- Eine stabile API fuer verschiedene Projekte.
- Anbieter austauschbar ueber Provider.
- Start mit kostenloser lokaler API ueber Ollama.
- Spaeter erweiterbar fuer OpenAI-kompatible APIs, OpenAI, Azure, Gemini usw.

## Installation in einem Projekt

```powershell
dotnet add reference C:\Users\ehsan\Documents\AILin\src\AILin\AILin.csproj
```

## Konfiguration

```json
{
  "AILin": {
    "DefaultProvider": "ollama",
    "Ollama": {
      "BaseUrl": "http://localhost:11434",
      "Model": "llama3.2",
      "Temperature": 0.3
    }
  }
}
```

## DI Registrierung

```csharp
using AILin.DependencyInjection;

builder.Services.AddAILin(builder.Configuration);
```

## Verwendung

```csharp
using AILin.Abstractions;

public sealed class ArticleService(IAILinClient ai)
{
    public Task<string> ImproveAsync(string content)
    {
        return ai.CompleteTextAsync(
            content,
            "Verbessere den Text auf Deutsch. Behalte Inhalt und Ton bei.");
    }
}
```

## Ollama lokal starten

```powershell
ollama pull llama3.2
ollama serve
```

## Pakete

| Paket | Inhalt |
|---|---|
| `AILin` | Client und Provider (Ollama, OpenAI-kompatibel, z. B. Groq oder Google Gemini) |
| `AILin.Assistant` | AiLin-Assistent: beantwortet Fragen zu einer Anwendung aus deren Wissen (Hilfetexte) und Live-Fakten (Status, offene Aufgaben). Ohne Modell oder bei Fehlern antwortet er mit einer eingebauten Stichwortsuche. |
| `AILin.Assistant.Blazor` | Chat für Blazor: runder Knopf mit dem AiLin-Icon unten rechts, Chatfenster mit Quellen und Vorschlägen (Deutsch und Englisch eingebaut). |

Die Pakete liegen in GitHub Packages (`https://nuget.pkg.github.com/EhsanHn-code/index.json`).
Version in `Directory.Build.props` erhöhen und nach `main` mergen, dann veröffentlicht `.github/workflows/publish.yml`.
Ohne GitHub Actions: `publish-local.ps1` vom eigenen PC.

## Assistent einbauen

```csharp
using AILin.Assistant;

builder.Services.AddAILinAssistant(builder.Configuration);
builder.Services.AddAssistantKnowledge(
[
    new AssistantKnowledge("billing", "Abrechnung", "Abos und Zahlungen der Mitglieder ansehen …", "/billing", ["Rechnung", "payments"])
]);
// Live-Fakten (optional):
builder.Services.AddScoped<IAssistantFactSource, MeineStatusQuelle>();
```

```json
{
  "AILin": {
    "DefaultProvider": "openai-compatible",
    "OpenAICompatible": {
      "BaseUrl": "https://api.groq.com/openai",
      "ApiKey": "<Schlüssel>",
      "Model": "llama-3.3-70b-versatile"
    },
    "Assistant": {
      "Application": "das Admin-Portal von Gilas",
      "Instructions": "Antworte freundlich und kurz."
    }
  }
}
```

Google Gemini (kostenloser Tarif) geht genauso: `BaseUrl` `https://generativelanguage.googleapis.com/v1beta/openai`,
`ChatCompletionsEndpoint` `/chat/completions`, `Model` z. B. `gemini-2.5-flash`.

Ohne `ApiKey` antwortet der Assistent nur aus der Hilfe-Suche.

In Blazor (interaktiv):

```razor
<AILin.Assistant.Blazor.AILinChat Language="de" Roles="@roles" Suggestions="@(["Wo sehe ich Zahlungen?"])" />
```

Das Icon (`assets/ailin.svg`, im Paket `_content/AILin.Assistant.Blazor/ailin.svg`) ist aus dem Tanido-Orb (gold) entstanden:
Kopf im runden Orb, leuchtende Augen und Funken für „KI“.
