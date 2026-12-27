using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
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

    protected async Task<T> WithDb<T>(Func<LingoDbContext, Task<T>> action)
    {
        using var scope = factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<LingoDbContext>());
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await WithDb(db => db.Database.EnsureDeletedAsync());
        await factory.DisposeAsync();
    }
}
