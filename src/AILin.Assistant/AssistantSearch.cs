using System.Globalization;
using System.Text;

namespace AILin.Assistant;

/// <summary>
/// Simple keyword search over the knowledge (no model needed): words are lower-cased, accents and
/// umlauts folded (ä = ae = a), short German and English endings cut, and matches in the title
/// and keywords count more than in the text.
/// </summary>
public static class AssistantSearch
{
    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "der", "die", "das", "den", "dem", "des", "ein", "eine", "einen", "einem", "einer", "und", "oder", "ist", "sind",
        "wo", "wie", "was", "wer", "warum", "kann", "ich", "man", "mit", "fur", "von", "auf", "im", "in", "zu", "zum",
        "zur", "es", "nicht", "mein", "meine", "bei", "an", "am", "auch", "noch", "gibt", "finde", "find",
        "the", "a", "an", "and", "or", "is", "are", "where", "how", "what", "who", "why", "can", "i", "do", "does",
        "to", "of", "for", "on", "at", "my", "it", "not", "with", "there"
    };

    public static IReadOnlyList<(AssistantKnowledge Knowledge, double Score)> Search(
        string question, IEnumerable<AssistantKnowledge> knowledge, int max)
    {
        var words = Words(question).Where(w => !StopWords.Contains(w)).Distinct().ToList();

        if (words.Count == 0)
        {
            return [];
        }

        return knowledge
            .Select(k => (Knowledge: k, Score: Score(words, k)))
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .Take(max)
            .ToList();
    }

    private static double Score(IReadOnlyList<string> words, AssistantKnowledge knowledge)
    {
        var title = Words(knowledge.Title).ToHashSet();
        var keywords = (knowledge.Keywords ?? []).SelectMany(Words).ToHashSet();
        var text = Words(knowledge.Content).ToList();
        var textSet = text.ToHashSet();

        double score = 0;
        foreach (var word in words)
        {
            if (title.Contains(word)) score += 3;
            if (keywords.Contains(word)) score += 2.5;
            if (textSet.Contains(word)) score += 1 + Math.Min(2, text.Count(t => t == word) * 0.2);
            else if (word.Length >= 5 && (title.Concat(keywords).Concat(textSet)).Any(t => t.StartsWith(word[..5], StringComparison.Ordinal)))
                score += 0.5;
        }

        return score;
    }

    /// <summary>Normalized words of a text.</summary>
    public static IEnumerable<string> Words(string text)
    {
        var folded = Fold(text);
        var builder = new StringBuilder();

        foreach (var c in folded)
        {
            if (char.IsLetterOrDigit(c))
            {
                builder.Append(c);
            }
            else if (builder.Length > 0)
            {
                yield return Stem(builder.ToString());
                builder.Clear();
            }
        }

        if (builder.Length > 0)
        {
            yield return Stem(builder.ToString());
        }
    }

    private static string Fold(string text)
    {
        var lower = text.ToLowerInvariant()
            .Replace("ä", "a").Replace("ö", "o").Replace("ü", "u").Replace("ß", "ss")
            .Replace("ae", "a").Replace("oe", "o").Replace("ue", "u");
        var decomposed = lower.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }

    private static string Stem(string word)
    {
        if (word.Length <= 4)
        {
            return word;
        }

        foreach (var ending in new[] { "ungen", "ung", "en", "er", "es", "e", "n", "s", "ing", "ed" })
        {
            if (word.Length - ending.Length >= 4 && word.EndsWith(ending, StringComparison.Ordinal))
            {
                return word[..^ending.Length];
            }
        }

        return word;
    }
}
