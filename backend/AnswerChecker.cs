namespace Lingo.Api;

public enum DiffKind { Equal, Typo, Wrong, Missing, Extra }

public record DiffPart(DiffKind Kind, string? Expected, string? Given);

public record CheckResult(bool Correct, int VariantIndex, IReadOnlyList<DiffPart> Diff);

/// <summary>Vergleicht eine Antwort wortweise mit allen erlaubten Übersetzungen.</summary>
public static class AnswerChecker
{
    private const int TypoCost = 1;
    // Größer als jede mögliche Zahl von Tippfehlern: Antworten haben höchstens 500 Zeichen.
    private const int ErrorCost = 1000;
    private const int MinTypoLength = 5;

    /// <param name="knownWords">Alle bekannten Wörter in der Form von <see cref="WordSplitter.Key"/>.</param>
    public static CheckResult Check(
        string answer, IReadOnlyList<string[]> variants, IReadOnlySet<string> knownWords)
    {
        var given = WordSplitter.Split(answer);
        var (cost, index, diff) = variants
            .Select((expected, index) =>
            {
                var (cost, diff) = Align(expected, given, knownWords);
                return (cost, index, diff);
            })
            .MinBy(match => (match.cost, match.index));
        return new CheckResult(cost < ErrorCost, index, diff);
    }

    /// <summary>
    /// Verzeiht genau einen Vertipper in längeren Wörtern, aber nichts, was nach Grammatik
    /// aussieht: Endungen, andere Zeitformen und andere bekannte Wörter bleiben Fehler.
    /// </summary>
    public static bool IsTypo(string expected, string given, IReadOnlySet<string> knownWords)
    {
        var a = WordSplitter.Fold(expected);
        var b = WordSplitter.Fold(given);
        if (a == b)
        {
            return true;
        }
        if (a.Length < MinTypoLength || b.Length < 2 || a[^2..] != b[^2..]
            || knownWords.Contains(WordSplitter.Key(given)))
        {
            return false;
        }

        var start = 0;
        while (start < Math.Min(a.Length, b.Length) && a[start] == b[start])
        {
            start++;
        }
        var end = 0;
        while (end < Math.Min(a.Length, b.Length) - start && a[^(end + 1)] == b[^(end + 1)])
        {
            end++;
        }
        var middleA = a[start..^end];
        var middleB = b[start..^end];

        var singleEdit = middleA.Length <= 1 && middleB.Length <= 1;
        var swapped = middleA.Length == 2 && middleB.Length == 2
            && middleA[0] == middleB[1] && middleA[1] == middleB[0];
        if (!singleEdit && !swapped)
        {
            return false;
        }

        var inflected = a.EndsWith('e') || a.EndsWith("en", StringComparison.Ordinal);
        return !(inflected && LooksLikeOtherForm(middleA, middleB));
    }

    // Bei Wörtern auf -e/-en: werkten/werken, gaven/geven, moesten/moeten, liggen/leggen.
    private static bool LooksLikeOtherForm(string expected, string given)
    {
        const string vowels = "aeiouy";
        var changed = expected + given;
        return changed.AsSpan().ContainsAny('t', 'd')
            || changed == "s"
            || (expected.Length == 1 && given.Length == 1
                && vowels.Contains(expected) && vowels.Contains(given));
    }

    // Editierabstand über Wörter, danach Rückverfolgung des günstigsten Wegs.
    private static (int Cost, List<DiffPart> Diff) Align(
        string[] expected, string[] given, IReadOnlySet<string> knownWords)
    {
        var substitution = new int[expected.Length, given.Length];
        var cost = new int[expected.Length + 1, given.Length + 1];
        for (var i = 0; i <= expected.Length; i++)
        {
            for (var j = 0; j <= given.Length; j++)
            {
                if (i == 0 || j == 0)
                {
                    cost[i, j] = (i + j) * ErrorCost;
                    continue;
                }
                substitution[i - 1, j - 1] = SubstitutionCost(expected[i - 1], given[j - 1], knownWords);
                cost[i, j] = Math.Min(
                    cost[i - 1, j - 1] + substitution[i - 1, j - 1],
                    Math.Min(cost[i - 1, j], cost[i, j - 1]) + ErrorCost);
            }
        }

        var diff = new List<DiffPart>();
        for (int i = expected.Length, j = given.Length; i > 0 || j > 0;)
        {
            if (i > 0 && j > 0 && cost[i, j] == cost[i - 1, j - 1] + substitution[i - 1, j - 1])
            {
                var kind = substitution[i - 1, j - 1] switch
                {
                    0 => DiffKind.Equal,
                    TypoCost => DiffKind.Typo,
                    _ => DiffKind.Wrong,
                };
                diff.Add(new DiffPart(kind, expected[--i], given[--j]));
            }
            else if (i > 0 && cost[i, j] == cost[i - 1, j] + ErrorCost)
            {
                diff.Add(new DiffPart(DiffKind.Missing, expected[--i], null));
            }
            else
            {
                diff.Add(new DiffPart(DiffKind.Extra, null, given[--j]));
            }
        }
        diff.Reverse();
        return (cost[expected.Length, given.Length], diff);
    }

    private static int SubstitutionCost(string expected, string given, IReadOnlySet<string> knownWords) =>
        WordSplitter.Key(expected) == WordSplitter.Key(given) ? 0
        : IsTypo(expected, given, knownWords) ? TypoCost
        : ErrorCost;
}
