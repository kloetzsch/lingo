using System.Text.Json;
using System.Text.Json.Serialization;
using Lingo.Api;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddValidation();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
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
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<LingoDbContext>().Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/api/health");
app.MapLessons();
app.MapPractice();
app.MapAttempts();

app.Run();
