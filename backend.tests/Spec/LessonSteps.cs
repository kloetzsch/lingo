using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Reqnroll;

namespace Lingo.Api.Tests;

/// <summary>Schritte für <c>spec/lektionen</c>.</summary>
[Binding]
public class LessonSteps(App app)
{
    private const string CountedTitle = "Zahlen";

    /// <summary>Die Antwort auf die letzte Prüfung oder den letzten Import.</summary>
    private ImportReport? report;

    private List<LessonSummary> overview = [];

    [Given("die Lektion {string} enthält diese Sätze:")]
    public Task GivenLesson(string title, DataTable table) => app.Import(title, Sentences(table));

    [Given("ich habe eine Lektion mit {int} Sätzen importiert")]
    public Task GivenCountedLesson(int count) => app.Import(CountedTitle, Numbered(1, count));

    [Given("der Satz {string} ist in {int} Tagen wieder fällig")]
    public Task GivenDueSentence(string source, int days) => app.SetProgress(source, 1, app.Today.AddDays(days));

    [Given("der Satz {string} ist heute nach {int} Tagen wieder fällig")]
    public Task GivenDueToday(string source, int interval) =>
        app.SetProgress(source, App.StageOf(interval), app.Today);

    [Given("es gibt die Lektionen {string} und {string}")]
    public async Task GivenTwoLessons(string first, string second)
    {
        await app.Import(first, ($"{first} 1", ["een"]));
        await app.Import(second, ($"{second} 1", ["twee"]));
    }

    [When("ich dieses JSON importiere:")]
    public Task WhenJsonImported(string json) => Send("import", new ImportRequest(json));

    [When("ich dieses JSON prüfe:")]
    public Task WhenJsonChecked(string json) => Send("preview", new ImportRequest(json));

    [When("ich die Lektion {string} mit diesen Sätzen prüfe:")]
    public Task WhenLessonChecked(string title, DataTable table) =>
        Send("preview", App.Json(title, Sentences(table)));

    [When("ich die Lektion {string} mit diesen Sätzen importiere:")]
    public Task WhenLessonImported(string title, DataTable table) =>
        Send("import", App.Json(title, Sentences(table)));

    [When("ich eine Lektion mit {int} Sätzen importiere")]
    public Task WhenCountedLessonImported(int count) =>
        Send("import", App.Json(CountedTitle, Numbered(1, count)));

    [When("ich für sie {int} weiteren Satz importiere")]
    public async Task WhenSentencesAdded(int count)
    {
        var existing = (await app.Sentences(CountedTitle)).Count;
        await Send("import", App.Json(CountedTitle, Numbered(existing + 1, count)));
    }

    [When("^ich eine Lektion prüfe, in der (der Titel|der erste deutsche Satz|die erste Übersetzung) (\\d+) Zeichen lang ist$")]
    public Task WhenTooLongTextChecked(string part, int length)
    {
        var text = new string('x', length);
        return Send("preview", App.Json(
            part == "der Titel" ? text : "Lang",
            (part == "der erste deutsche Satz" ? text : "Danke!",
                [part == "die erste Übersetzung" ? text : "Bedankt!"])));
    }

    [When("ich den Satz {string} ohne Hilfe richtig beantworte")]
    public async Task WhenAnswered(string source)
    {
        var solution = await app.Db(db => db.Sentences
            .Where(sentence => sentence.Source == source)
            .SelectMany(sentence => sentence.Variants)
            .OrderBy(variant => variant.Position)
            .Select(variant => variant.Text)
            .FirstAsync());
        var response = await app.Http.PostAsJsonAsync("/api/attempts", new AttemptRequest(
            Guid.NewGuid(), await app.SentenceId(source), solution, UsedTiles: false, IsRepeat: false));
        response.EnsureSuccessStatusCode();
    }

    [When("ich die Übersicht öffne")]
    public async Task WhenOverviewOpened() => overview = await app.Lessons();

    [Then("zeigt sie:")]
    public void ThenOverviewShows(DataTable table) =>
        Assert.Equal(
            table.Rows.Select(row =>
                (row["Lektion"], int.Parse(row["Sätze"]), int.Parse(row["fällig"]), int.Parse(row["neu"]))),
            overview.Select(lesson => (lesson.Title, lesson.SentenceCount, lesson.DueCount, lesson.NewCount)));

    [Then("stehen dort nacheinander {string} und {string}")]
    public void ThenOverviewOrder(string first, string second) =>
        Assert.Equal([first, second], overview.Select(lesson => lesson.Title));

    [Then("enthält die Lektion {string} diese Sätze:")]
    public async Task ThenLessonContains(string title, DataTable table) =>
        Assert.Equal(
            table.Rows.Select(row => (row["Deutsch"], row["Niederländisch"])),
            (await app.Sentences(title)).Select(sentence =>
                (sentence.Source, string.Join(" / ", sentence.Variants))));

    [Then("zeigt die Prüfung:")]
    public void ThenPreviewShows(DataTable table)
    {
        var row = Assert.Single(table.Rows);
        Assert.Empty(report!.Errors);
        Assert.Equal(row["Titel"], report.Title);
        Assert.Equal(int.Parse(row["Sätze"]), report.SentenceCount);
        // Das Neue zeigt die App nur bei einer vorhandenen Lektion.
        var existing = table.Header.Contains("neue Sätze");
        Assert.Equal(!existing, report.IsNew);
        if (existing)
        {
            Assert.Equal(int.Parse(row["neue Sätze"]), report.NewSentences);
            Assert.Equal(int.Parse(row["neue Übersetzungen"]), report.NewVariants);
        }
    }

    [Then("es ist nichts gespeichert")]
    public async Task ThenNothingStored()
    {
        Assert.Empty(await app.Lessons());
        Assert.Equal(0, await app.Db(db => db.Sentences.CountAsync()));
    }

    [Then("^erscheint der Fehler: (.*)$")]
    public void ThenError(string message) => Assert.Equal([message], report!.Errors);

    [Then("^erscheint der Hinweis: (.*)$")]
    public void ThenWarning(string message) => Assert.Contains(message, report!.Warnings);

    [Then("erscheint kein Hinweis")]
    public void ThenNoWarning()
    {
        Assert.Empty(report!.Errors);
        Assert.Empty(report.Warnings);
    }

    [Then("die Lektion hat danach {int} Sätze")]
    public async Task ThenSentenceCount(int count) =>
        Assert.Equal(count, (await app.Sentences(report!.Title!)).Count);

    [Then("der Satz {string} hat die Übersetzungen {string} und {string}")]
    public async Task ThenTranslations(string source, string first, string second)
    {
        var sentence = Assert.Single(await app.Sentences(report!.Title!), sentence => sentence.Source == source);
        Assert.Equal([first, second], sentence.Variants);
    }

    [Then("es gibt nur diese eine Lektion")]
    public async Task ThenOnlyThisLesson() =>
        Assert.Equal(report!.Title, Assert.Single(await app.Lessons()).Title);

    [Then("ist der Satz {string} weiterhin in {int} Tagen fällig")]
    [Then("ist der Satz {string} in {int} Tagen wieder fällig")]
    public async Task ThenDueIn(string source, int days) =>
        Assert.Equal(app.Today.AddDays(days), await app.DueOn(source));

    /// <summary>Prüfen oder Importieren; auch ein abgelehnter Import liefert einen Bericht.</summary>
    private async Task Send(string action, ImportRequest request)
    {
        var response = await app.Http.PostAsJsonAsync($"/api/lessons/{action}", request);
        if (response.StatusCode != HttpStatusCode.BadRequest)
        {
            response.EnsureSuccessStatusCode();
        }
        report = await response.Content.ReadFromJsonAsync<ImportReport>();
    }

    // „/“ trennt mehrere Übersetzungen, die erste ist die Hauptlösung.
    private static (string, string[])[] Sentences(DataTable table) =>
        [.. table.Rows.Select(row => (row["Deutsch"], row["Niederländisch"].Split(" / ")))];

    private static (string, string[])[] Numbered(int first, int count) =>
        [.. Enumerable.Range(first, count).Select(i => ($"Satz {i}", new[] { $"zin {i}" }))];
}
