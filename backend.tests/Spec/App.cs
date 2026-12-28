using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Reqnroll;

namespace Lingo.Api.Tests;

/// <summary>Die App eines Szenarios: Reqnroll erzeugt sie je Szenario und reicht sie den Schrittklassen.</summary>
[Binding]
public class App : ApiTest
{
    public HttpClient Http => Client;

    public FakeTimeProvider Clock => Time;

    /// <summary>Der heutige Tag, wie ihn die App zählt.</summary>
    public DateOnly Today => new LocalCalendar(Time, TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin")).Today;

    public Task<T> Db<T>(Func<LingoDbContext, Task<T>> action) => WithDb(action);

    public Task<int> Import(string title, params (string De, string[] Nl)[] sentences) =>
        ImportLesson(title, sentences);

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
