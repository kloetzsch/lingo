using System.Text.Json;
using System.Text.Json.Serialization;
using Lingo.Api;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddContract();
builder.Services.AddValidation();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
    // Sonst wären Zahlen auch als Text erlaubt und stünden so in der OpenAPI.
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(services => new LocalCalendar(
    services.GetRequiredService<TimeProvider>(),
    TimeZoneInfo.FindSystemTimeZoneById(builder.Configuration["TimeZone"] ?? "Europe/Berlin")));
builder.Services.AddDbContext<LingoDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Lingo")));
builder.Services.AddHealthChecks().AddDbContextCheck<LingoDbContext>();

var app = builder.Build();

// Ausstehende Migrationen beim Start einspielen. Bequem bei einer einzelnen
// Backend-Instanz; bei mehreren besser als eigenen Deployment-Schritt ausführen.
if (!OpenApi.IsGenerating)
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<LingoDbContext>().Database.MigrateAsync();
}

app.MapContract();
app.MapHealthChecks("/api/health");
app.MapLessons();
app.MapPractice();
app.MapAttempts();

app.Run();
