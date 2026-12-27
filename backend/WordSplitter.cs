using System.Globalization;
using System.Text;

namespace Lingo.Api;

/// <summary>Zerlegt Sätze in Wörter und macht Wörter vergleichbar.</summary>
public static class WordSplitter
{
    // Niederländische Kurzformen, deren führender Apostroph zum Wort gehört.
    private static readonly HashSet<string> Clitics =
        new(StringComparer.OrdinalIgnoreCase) { "'s", "'t", "'n", "'k", "'m", "'r" };

    /// <summary>Wörter in Originalschreibung, ohne Satzzeichen am Rand.</summary>
    public static string[] Split(string text) =>
        text.Normalize(NormalizationForm.FormC)
            .Replace('’', '\'')
            .Replace('‘', '\'')
            .Replace('ʼ', '\'')
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(Trim)
            .Where(word => word.Length > 0)
            .ToArray();

    /// <summary>Vergleichsform ohne Beachtung der Groß-/Kleinschreibung.</summary>
    public static string Key(string word) => word.ToLowerInvariant();

    /// <summary>Vergleichsform zusätzlich ohne Akzente.</summary>
    public static string Fold(string word) =>
        string.Concat(Key(word)
            .Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
            .Normalize(NormalizationForm.FormC);

    private static string Trim(string token)
    {
        var start = 0;
        var end = token.Length;
        while (start < end && !char.IsLetterOrDigit(token[start]))
        {
            start++;
        }
        while (end > start && !char.IsLetterOrDigit(token[end - 1]))
        {
            end--;
        }
        if (start > 0 && Clitics.Contains(token[(start - 1)..end]))
        {
            start--;
        }
        return token[start..end];
    }
}
