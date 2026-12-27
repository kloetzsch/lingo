using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace Lingo.Api;

public record ParsedSentence(string Source, List<string> Variants);

public record ParsedLesson(string Title, List<ParsedSentence> Sentences);

public record ImportReport(
    string? Title,
    bool IsNew,
    int SentenceCount,
    int NewSentences,
    int NewVariants,
    List<string> Errors,
    List<string> Warnings);

public static partial class LessonImport
{
    /// <summary>Liest das JSON einer Lektion. Bei Fehlern ist <c>Lesson</c> <c>null</c>.</summary>
    public static (ParsedLesson? Lesson, List<string> Errors, List<string> Warnings) Parse(string json)
    {
        var errors = new List<string>();
        var warnings = new List<string>();
        try
        {
            using var document = JsonDocument.Parse(CodeFence().Replace(json, "$1"));
            var lesson = ReadLesson(document.RootElement, errors, warnings);
            return (errors.Count == 0 ? lesson : null, errors, warnings);
        }
        // InvalidOperationException: ungültige Unicode-Escapes wie "\ud800".
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            return (null, ["Das ist kein gültiges JSON."], []);
        }
    }

    /// <summary>
    /// Ergänzt die Lektion im Kontext um neue Sätze und Varianten, ohne zu speichern.
    /// Vorhandenes bleibt unverändert.
    /// </summary>
    public static async Task<ImportReport> Merge(LingoDbContext db, ParsedLesson parsed, List<string> warnings)
    {
        var titleKey = parsed.Title.ToLowerInvariant();
        var lesson = await db.Lessons
            .Include(lesson => lesson.Sentences)
            .ThenInclude(sentence => sentence.Variants)
            .AsSplitQuery()
            .SingleOrDefaultAsync(lesson => lesson.TitleKey == titleKey);
        var isNew = lesson is null;
        if (lesson is null)
        {
            lesson = new Lesson { Title = parsed.Title, TitleKey = titleKey };
            db.Lessons.Add(lesson);
        }

        var newSentences = 0;
        var newVariants = 0;
        var position = lesson.Sentences.Select(sentence => sentence.Position + 1).DefaultIfEmpty().Max();
        foreach (var (source, variants) in parsed.Sentences)
        {
            var sentence = lesson.Sentences.Find(sentence => sentence.Source == source);
            if (sentence is null)
            {
                sentence = new Sentence { Source = source, Position = position++ };
                lesson.Sentences.Add(sentence);
                newSentences++;
                variants.ForEach(text => AddVariant(sentence, text, VariantOrigin.Import));
            }
            else
            {
                newVariants += variants.Count(text => AddVariant(sentence, text, VariantOrigin.Import) is not null);
            }
        }

        if (lesson.Sentences.Count < UnitSize)
        {
            warnings = [.. warnings, $"Die Lektion hat weniger als {UnitSize} Sätze, Einheiten werden kürzer."];
        }
        return new ImportReport(
            lesson.Title, isNew, parsed.Sentences.Count, newSentences, newVariants, [], warnings);
    }

    /// <summary>Hängt eine Übersetzung an, außer es gibt sie schon. Dann ist das Ergebnis <c>null</c>.</summary>
    public static Variant? AddVariant(Sentence sentence, string text, VariantOrigin origin)
    {
        var words = WordSplitter.Split(text);
        if (sentence.Variants.Any(variant => SameWords(variant.Words, words)))
        {
            return null;
        }
        var variant = new Variant
        {
            Text = text,
            Words = words,
            Origin = origin,
            Position = sentence.Variants.Select(variant => variant.Position + 1).DefaultIfEmpty().Max(),
        };
        sentence.Variants.Add(variant);
        return variant;
    }

    private const int UnitSize = 15;

    private static bool SameWords(string[] a, string[] b) =>
        a.Select(WordSplitter.Key).SequenceEqual(b.Select(WordSplitter.Key));

    private static ParsedLesson? ReadLesson(JsonElement root, List<string> errors, List<string> warnings)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            errors.Add("Erwartet wird ein Objekt mit \"title\" und \"sentences\".");
            return null;
        }

        var title = ReadText(root, "title");
        if (title.Length == 0)
        {
            errors.Add("Der Titel fehlt.");
        }
        else if (title.Length > Lesson.MaxTitleLength)
        {
            errors.Add($"Der Titel ist länger als {Lesson.MaxTitleLength} Zeichen.");
        }

        if (!root.TryGetProperty("sentences", out var list)
            || list.ValueKind != JsonValueKind.Array || list.GetArrayLength() == 0)
        {
            errors.Add("Die Lektion enthält keine Sätze.");
            return null;
        }

        var sentences = new List<ParsedSentence>();
        foreach (var (index, element) in list.EnumerateArray().Index())
        {
            if (ReadSentence(element, $"Satz {index + 1}: ", errors) is not { } sentence)
            {
                continue;
            }
            var existing = sentences.Find(other => other.Source == sentence.Source);
            if (existing is not null)
            {
                var warning = $"„{sentence.Source}“ kommt mehrfach vor, die Übersetzungen wurden zusammengeführt.";
                if (!warnings.Contains(warning))
                {
                    warnings.Add(warning);
                }
            }
            else
            {
                existing = new ParsedSentence(sentence.Source, []);
                sentences.Add(existing);
            }
            foreach (var text in sentence.Variants)
            {
                var words = WordSplitter.Split(text);
                if (!existing.Variants.Any(other => SameWords(WordSplitter.Split(other), words)))
                {
                    existing.Variants.Add(text);
                }
            }
        }
        return new ParsedLesson(title, sentences);
    }

    private static ParsedSentence? ReadSentence(JsonElement element, string prefix, List<string> errors)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            errors.Add(prefix + "Erwartet wird ein Objekt mit \"de\" und \"nl\".");
            return null;
        }

        var before = errors.Count;
        var source = ReadText(element, "de");
        if (source.Length == 0)
        {
            errors.Add(prefix + "Der deutsche Text fehlt.");
        }

        var variants = new List<string>();
        if (!element.TryGetProperty("nl", out var list)
            || list.ValueKind != JsonValueKind.Array || list.GetArrayLength() == 0
            || list.EnumerateArray().Any(item => item.ValueKind != JsonValueKind.String))
        {
            errors.Add(prefix + "\"nl\" muss eine Liste mit mindestens einer Übersetzung sein.");
        }
        else
        {
            variants = list.EnumerateArray().Select(item => Clean(item.GetString()!)).ToList();
            if (variants.Any(text => WordSplitter.Split(text).Length == 0))
            {
                errors.Add(prefix + "Eine Übersetzung ist leer.");
            }
        }

        if (variants.Append(source).Any(text => text.Length > Sentence.MaxTextLength))
        {
            errors.Add(prefix + $"Ein Text ist länger als {Sentence.MaxTextLength} Zeichen.");
        }
        return errors.Count == before ? new ParsedSentence(source, variants) : null;
    }

    private static string ReadText(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? Clean(value.GetString()!)
            : "";

    // Steuerzeichen (PostgreSQL lehnt \0 ab) und mehrfache Leerzeichen zu einem Leerzeichen.
    private static string Clean(string text) => Blanks().Replace(text, " ").Trim();

    [GeneratedRegex(@"[\s\p{Cc}]+")]
    private static partial Regex Blanks();

    [GeneratedRegex(@"^\s*```\w*\s*(.*?)\s*```\s*$", RegexOptions.Singleline)]
    private static partial Regex CodeFence();
}
