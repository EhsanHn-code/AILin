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
