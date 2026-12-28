namespace Lingo.Api;

/// <param name="Order">Reihenfolge beim Import.</param>
/// <param name="DueOn">Fälligkeit, <c>null</c> bei einem neuen Satz.</param>
public record Candidate(int SentenceId, int Order, DateOnly? DueOn);

/// <summary>Stellt Übungseinheiten und Wortkacheln zusammen.</summary>
public static class UnitComposer
{
    public const int Size = 15;

    private const int MaxWrongTiles = 4;

    /// <summary>Fällige Sätze, dann neue, dann die als Nächstes fälligen; gemischt.</summary>
    public static List<int> Compose(
        IEnumerable<Candidate> candidates, DateOnly today, bool shuffleNew, Random random)
    {
        var all = candidates.ToList();
        var due = all.Where(candidate => candidate.DueOn <= today).OrderBy(candidate => candidate.DueOn);
        var fresh = all.Where(candidate => candidate.DueOn is null)
            .OrderBy(candidate => shuffleNew ? random.Next() : candidate.Order);
        var later = all.Where(candidate => candidate.DueOn > today).OrderBy(candidate => candidate.DueOn);

        var unit = due.Concat(fresh).Concat(later).Take(Size).Select(candidate => candidate.SentenceId).ToArray();
        random.Shuffle(unit);
        return [.. unit];
    }

    /// <summary>Wörter der Hauptlösung und einige falsche aus derselben Lektion, gemischt.</summary>
    public static string[] Tiles(Sentence sentence, IEnumerable<Sentence> lessonSentences, Random random)
    {
        var allowed = sentence.Variants
            .SelectMany(variant => variant.Words)
            .Select(WordSplitter.Key)
            .ToHashSet();
        var wrong = lessonSentences
            .SelectMany(MainWords)
            .Where(word => !allowed.Contains(WordSplitter.Key(word)))
            .DistinctBy(WordSplitter.Key)
            .ToArray();
        random.Shuffle(wrong);
        // Zufällige Zahl, damit die übrigen Kacheln nicht verraten, ob noch ein Wort fehlt.
        var wrongCount = random.Next(Math.Min(MaxWrongTiles, wrong.Length) + 1);

        string[] tiles = [.. MainWords(sentence), .. wrong.Take(wrongCount)];
        random.Shuffle(tiles);
        return tiles;
    }

    // Das erste Wort klein, damit die Großschreibung den Satzanfang nicht verrät.
    private static IEnumerable<string> MainWords(Sentence sentence) =>
        sentence.Variants.MinBy(variant => variant.Position)!.Words
            .Select((word, index) => index == 0 ? word.ToLowerInvariant() : word);
}
