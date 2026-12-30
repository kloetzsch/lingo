using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Reqnroll;

namespace Lingo.Api.Tests;

/// <summary>Der Satz, um den es im Szenario geht.</summary>
public class Exercise
{
    public const string Source = "Ich will Tee.";

    public int SentenceId { get; set; }

    /// <summary>Die erste ist die Hauptlösung.</summary>
    public string[] Translations { get; set; } = [];
}

/// <summary>Die App eines Szenarios: Reqnroll erzeugt sie je Szenario und reicht sie den Schrittklassen.</summary>
[Binding]
public class App : ApiTest
{
    public HttpClient Http => Client;

    public FakeTimeProvider Clock => Time;

    /// <summary>Der heutige Tag, wie ihn die App zählt.</summary>
    public DateOnly Today => Calendar.Today;

    public static ImportRequest Json(string title, params (string De, string[] Nl)[] sentences) =>
        LessonJson(title, sentences);

    public Task<T> Db<T>(Func<LingoDbContext, Task<T>> action) => WithDb(action);

    public Task<int> Import(string title, params (string De, string[] Nl)[] sentences) =>
        ImportLesson(title, sentences);

    public async Task<List<LessonSummary>> Lessons() =>
        (await Client.GetFromJsonAsync<List<LessonSummary>>("/api/lessons"))!;

    public async Task<int> LessonId(string title) =>
        Assert.Single(await Lessons(), lesson => lesson.Title == title).Id;

    /// <summary>Die Sätze der Lektion in der Reihenfolge, in der die App sie zeigt.</summary>
    public async Task<List<LessonSentence>> Sentences(string title) =>
        (await Client.GetFromJsonAsync<List<LessonSentence>>($"/api/lessons/{await LessonId(title)}/sentences"))!;

    public Task<int> SentenceId(string source) => WithDb(db => db.Sentences
        .Where(sentence => sentence.Source == source)
        .Select(sentence => sentence.Id)
        .SingleAsync());

    /// <summary>Die Stufe mit diesem Abstand; jede Stufe hat ihren eigenen.</summary>
    public static int StageOf(int interval)
    {
        var stage = Array.IndexOf([1, 3, 7, 14, 30], interval) + 1;
        Assert.True(stage > 0, $"Keine Stufe hat den Abstand {interval}.");
        return stage;
    }

    /// <summary>Setzt den Lernstand des Satzes mit diesem deutschen Text.</summary>
    public Task SetProgress(string source, int stage, DateOnly dueOn) => WithDb(async db =>
    {
        var sentence = await db.Sentences
            .Include(sentence => sentence.Progress)
            .SingleAsync(sentence => sentence.Source == source);
        var progress = sentence.Progress.SingleOrDefault();
        if (progress is null)
        {
            progress = new Progress();
            sentence.Progress.Add(progress);
        }
        progress.Stage = stage;
        progress.DueOn = dueOn;
        return await db.SaveChangesAsync();
    });

    /// <returns><c>null</c>, wenn der Satz noch nie geübt wurde.</returns>
    public Task<DateOnly?> DueOn(string source) => WithDb(db => db.Sentences
        .Where(sentence => sentence.Source == source)
        .Select(sentence => sentence.Progress.Select(progress => (DateOnly?)progress.DueOn).SingleOrDefault())
        .SingleAsync());

    /// <summary>Löscht die Testdatenbank des Szenarios.</summary>
    [AfterScenario]
    public Task Cleanup() => DisposeAsync();
}
