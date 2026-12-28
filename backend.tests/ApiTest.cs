using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Lingo.Api.Tests;

/// <summary>Startet die API mit eigener Datenbank und stellbarer Uhr für jeden Test.</summary>
public abstract class ApiTest : IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> factory;

    protected ApiTest()
    {
        var server = Environment.GetEnvironmentVariable("LINGO_TEST_DB")
            ?? throw new InvalidOperationException("LINGO_TEST_DB fehlt. Tests über ./dev starten.");
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseSetting("ConnectionStrings:Lingo", $"{server};Database=lingo_{Guid.NewGuid():N}");
            host.UseSetting("Logging:LogLevel:Default", "Warning");
            host.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(Time));
        });
        Client = factory.CreateClient();
    }

    protected FakeTimeProvider Time { get; } = new(DateTimeOffset.Parse("2027-01-10T12:00:00Z"));

    protected HttpClient Client { get; }

    /// <summary>Der Kalender, mit dem die App rechnet.</summary>
    protected LocalCalendar Calendar => factory.Services.GetRequiredService<LocalCalendar>();

    protected async Task<T> WithDb<T>(Func<LingoDbContext, Task<T>> action)
    {
        using var scope = factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<LingoDbContext>());
    }

    protected static ImportRequest LessonJson(string title, params (string De, string[] Nl)[] sentences) =>
        new(System.Text.Json.JsonSerializer.Serialize(new
        {
            title,
            sentences = sentences.Select(sentence => new { de = sentence.De, nl = sentence.Nl }),
        }));

    /// <summary>Importiert eine Lektion über die API und liefert ihre ID.</summary>
    protected async Task<int> ImportLesson(string title, params (string De, string[] Nl)[] sentences)
    {
        var response = await Client.PostAsJsonAsync("/api/lessons/import", LessonJson(title, sentences));
        response.EnsureSuccessStatusCode();
        return await WithDb(db => db.Lessons
            .Where(lesson => lesson.TitleKey == title.ToLowerInvariant())
            .Select(lesson => lesson.Id)
            .SingleAsync());
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await WithDb(db => db.Database.EnsureDeletedAsync());
        await factory.DisposeAsync();
    }
}
