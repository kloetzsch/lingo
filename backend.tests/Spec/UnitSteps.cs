using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Reqnroll;

namespace Lingo.Api.Tests;

/// <summary>Schritte für Einheiten und Kacheln.</summary>
[Binding]
public class UnitSteps(App app, Exercise exercise)
{
    // Genug, damit Zufall kein Szenario zum Wackeln bringt.
    private const int UnitTries = 20;
    private const int TileTries = 200;

    private enum Kind { Due, New, Later }

    /// <param name="DueIn">Tage bis zur Fälligkeit, <c>null</c> bei einem neuen Satz.</param>
    private record Prepared(string Lesson, string Source, int? DueIn)
    {
        public Kind Kind => DueIn is null ? Kind.New : DueIn <= 0 ? Kind.Due : Kind.Later;
    }

    /// <summary>Die vorbereiteten Sätze in der Reihenfolge des Imports.</summary>
    private readonly List<Prepared> prepared = [];
    private readonly List<UnitSentence[]> units = [];
    private readonly List<string[]> tiles = [];

    // Die Reihenfolge des Imports läuft der erwarteten Auswahl entgegen: Wer nur die ersten
    // Sätze nimmt, fällt auf.
    [Given("die Lektion {string} enthält {int} fällige, {int} neue und {int} noch nicht fällige Sätze")]
    public Task GivenMixedLesson(string title, int due, int fresh, int later) => Prepare(title,
    [
        .. Enumerable.Range(1, later).Select(days => (int?)days),
        .. Enumerable.Repeat((int?)null, fresh),
        .. Enumerable.Range(0, due).Select(days => (int?)-days),
    ]);

    [Given("die Lektion {string} enthält {int} Sätze, die seit {int} bis {int} Tagen fällig sind")]
    public Task GivenOverdueLesson(string title, int count, int from, int to)
    {
        Assert.Equal(count, to - from + 1);
        return Prepare(title, [.. Enumerable.Range(from, count).Select(days => (int?)-days)]);
    }

    [Given("die Lektion {string} enthält {int} Sätze, die in {int} bis {int} Tagen fällig werden")]
    public Task GivenLaterLesson(string title, int count, int from, int to)
    {
        Assert.Equal(count, to - from + 1);
        return Prepare(title, [.. Enumerable.Range(from, count).Reverse().Select(days => (int?)days)]);
    }

    [Given("dieselbe Lektion enthält auch {string}")]
    public async Task GivenOtherSentence(string translation)
    {
        var title = Assert.Single(await app.Lessons()).Title;
        await app.Import(title, ("Noch ein Satz.", [translation]));
    }

    [When("ich eine Einheit der Lektion {string} beginne")]
    public async Task WhenLessonUnit(string title) => await Start($"?lessonId={await app.LessonId(title)}");

    [When("ich mehrmals eine Einheit der Lektion {string} beginne")]
    public async Task WhenLessonUnitRepeatedly(string title)
    {
        for (var i = 0; i < UnitTries; i++)
        {
            await WhenLessonUnit(title);
        }
    }

    [When("ich eine zufällige Einheit beginne")]
    public Task WhenRandomUnit() => Start("");

    [When("ich mehrmals eine zufällige Einheit beginne")]
    public async Task WhenRandomUnitRepeatedly()
    {
        for (var i = 0; i < UnitTries; i++)
        {
            await WhenRandomUnit();
        }
    }

    [When("ich mir die Kacheln zeigen lasse")]
    public async Task WhenTilesShown() => tiles.Add((await app.Http.GetFromJsonAsync<string[]>(
        $"/api/sentences/{exercise.SentenceId}/tiles"))!);

    [When("ich mir die Kacheln immer wieder zeigen lasse")]
    public async Task WhenTilesShownRepeatedly()
    {
        for (var i = 0; i < TileTries; i++)
        {
            await WhenTilesShown();
        }
    }

    [Then("enthält die Einheit {int} fällige, {int} neue und {int} noch nicht fällige Sätze")]
    public void ThenUnitMix(int due, int fresh, int later)
    {
        var unit = Assert.Single(units);
        Assert.Equal(unit.Length, unit.Select(sentence => sentence.Source).Distinct().Count());
        var chosen = unit
            .Select(sentence => (Unit: sentence, prepared.Single(p => p.Source == sentence.Source).Kind))
            .ToList();
        Assert.Equal(
            (due, fresh, later),
            (chosen.Count(c => c.Kind == Kind.Due),
                chosen.Count(c => c.Kind == Kind.New),
                chosen.Count(c => c.Kind == Kind.Later)));
        // Die App kennzeichnet genau die neuen Sätze als neu.
        Assert.All(chosen, c => Assert.Equal(c.Kind == Kind.New, c.Unit.IsNew));
    }

    [Then("enthält die Einheit genau die Sätze, die seit {int} bis {int} Tagen fällig sind")]
    public void ThenOverdueChosen(int from, int to) =>
        AssertUnit(prepared.Where(p => -p.DueIn >= from && -p.DueIn <= to));

    [Then("enthält die Einheit genau die Sätze, die in {int} bis {int} Tagen fällig werden")]
    public void ThenLaterChosen(int from, int to) =>
        AssertUnit(prepared.Where(p => p.DueIn >= from && p.DueIn <= to));

    [Then("enthält die Einheit genau die ersten {int} Sätze der Lektion")]
    public void ThenFirstChosen(int count) => AssertUnit(prepared.Take(count));

    [Then("wechselt die Reihenfolge der Sätze")]
    public void ThenOrderChanges()
    {
        // Nur die Reihenfolge darf wechseln, nicht die Sätze.
        var first = units[0].Select(s => s.Source).Order().ToList();
        Assert.All(units, unit => Assert.Equal(first, unit.Select(s => s.Source).Order()));
        AssertVaries(units.Select(unit => unit.Select(s => s.Source)));
    }

    [Then("wechselt die Auswahl der Sätze")]
    public void ThenSelectionChanges() => AssertVaries(units.Select(unit => unit.Select(s => s.Source).Order()));

    [Then("liegen dort die Wörter {string}, {string} und {string}")]
    public void ThenTiles(string first, string second, string third) => AssertTiles(first, second, third);

    [Then("liegen dort die Wörter {string}, {string}, {string}, {string} und {string}")]
    public void ThenTiles(string first, string second, string third, string fourth, string fifth) =>
        AssertTiles(first, second, third, fourth, fifth);

    [Then("schwankt die Zahl der falschen Wörter zwischen {int} und {int}")]
    public async Task ThenWrongTilesVary(int min, int max)
    {
        // Alle Kacheln, die nicht zur Hauptlösung gehören, sind falsche.
        var solution = Words(exercise.Translations[0]);
        var allowed = exercise.Translations.SelectMany(Words).ToList();
        var lesson = Assert.Single(await app.Lessons(), l => l.Title == LearningSteps.Lesson);
        var lessonWords = (await app.Sentences(lesson.Title))
            .SelectMany(sentence => sentence.Variants)
            .SelectMany(Words)
            .ToList();
        var counts = tiles.Select(shown =>
        {
            var rest = shown.ToList();
            foreach (var word in solution)
            {
                var index = rest.FindIndex(tile => tile.Equals(word, StringComparison.OrdinalIgnoreCase));
                Assert.True(index >= 0, $"„{word}“ fehlt in den Kacheln.");
                rest.RemoveAt(index);
            }
            Assert.All(rest, tile =>
            {
                Assert.DoesNotContain(tile, allowed, StringComparer.OrdinalIgnoreCase);
                Assert.Contains(tile, lessonWords, StringComparer.OrdinalIgnoreCase);
            });
            return rest.Count;
        }).ToList();
        Assert.Equal(Enumerable.Range(min, max - min + 1), counts.Distinct().Order());
    }

    [Then("ist {string} manchmal dabei, aber nie {string}")]
    public void ThenShownOnlyAs(string word, string other)
    {
        // Hier kommt es auf Groß- und Kleinschreibung an.
        Assert.Contains(tiles, shown => shown.Contains(word, StringComparer.Ordinal));
        Assert.All(tiles, shown => Assert.DoesNotContain(other, shown, StringComparer.Ordinal));
    }

    [Then("{string} ist nie dabei")]
    public void ThenNeverShown(string word)
    {
        Assert.NotEmpty(tiles);
        Assert.All(tiles, shown => Assert.DoesNotContain(word, shown, StringComparer.OrdinalIgnoreCase));
    }

    // Die Wörter der Beispielsätze: an Leerzeichen getrennt, ohne Satzzeichen.
    private static IEnumerable<string> Words(string translation) =>
        translation.Split(' ').Select(word => word.Trim('.', '!', '?', ','));

    private async Task Prepare(string title, int?[] dueIn)
    {
        var sentences = dueIn.Select((days, i) => new Prepared(title, $"{title} {i + 1}", days)).ToList();
        await app.Import(title, [.. sentences.Select(s => (s.Source, new[] { "zin" }))]);
        foreach (var sentence in sentences.Where(s => s.DueIn is not null))
        {
            await app.SetProgress(sentence.Source, 1, app.Today.AddDays(sentence.DueIn!.Value));
        }
        prepared.AddRange(await ReverseNew(sentences));
    }

    // Sonst liefe die Reihenfolge des Imports mit den IDs, und die Datenbank lieferte sie auch ohne
    // Sortierung richtig. Liefert die Sätze in der Reihenfolge des Imports.
    private Task<List<Prepared>> ReverseNew(List<Prepared> sentences) => app.Db(async db =>
    {
        var sources = sentences.Select(s => s.Source).ToList();
        var stored = await db.Sentences.Where(s => sources.Contains(s.Source)).ToListAsync();
        var fresh = stored
            .Where(s => sentences.Single(p => p.Source == s.Source).Kind == Kind.New)
            .OrderBy(s => s.Id)
            .ToList();
        var positions = fresh.Select(s => s.Position).Order().Reverse().ToList();
        for (var i = 0; i < fresh.Count; i++)
        {
            fresh[i].Position = positions[i];
        }
        await db.SaveChangesAsync();
        return stored.OrderBy(s => s.Position).Select(s => sentences.Single(p => p.Source == s.Source)).ToList();
    });

    private async Task Start(string query) => units.Add(
        [.. (await app.Http.GetFromJsonAsync<Unit>("/api/units" + query))!.Sentences]);

    private void AssertUnit(IEnumerable<Prepared> expected) =>
        Assert.Equal(
            expected.Select(p => p.Source).Order(),
            Assert.Single(units).Select(sentence => sentence.Source).Order());

    private static void AssertVaries(IEnumerable<IEnumerable<string>> tries) =>
        Assert.True(tries.Select(sources => string.Join('|', sources)).Distinct().Count() > 1);

    private void AssertTiles(params string[] expected) =>
        Assert.Equal(
            expected.Order(StringComparer.Ordinal),
            Assert.Single(tiles).Order(StringComparer.Ordinal));
}
