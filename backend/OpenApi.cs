using System.Reflection;

namespace Lingo.Api;

/// <summary>
/// Die OpenAPI ist der Vertrag mit dem Frontend: Sie entsteht beim Bauen aus den Endpunkten,
/// und aus ihr entsteht der Client des Frontends. Siehe „Architektur“ in der README.
/// </summary>
public static class OpenApi
{
    private const string DocumentPath = "/api/openapi.json";

    /// <summary>
    /// Beim Bauen startet .NET die App kurz, um die OpenAPI zu erzeugen. Eine Datenbank gibt es dabei nicht.
    /// </summary>
    public static bool IsGenerating { get; } =
        Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";

    public static void AddContract(this IServiceCollection services) =>
        services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = "Lingo API";
            // Sonst stünde hier die Adresse aus der Anfrage. nginx reicht den Port nicht weiter,
            // „Try it out“ liefe damit auf Port 80. Ohne Angabe gilt die Adresse der Seite.
            document.Servers = null;
            return Task.CompletedTask;
        }));

    public static void MapContract(this WebApplication app)
    {
        app.MapOpenApi(DocumentPath);
        app.UseSwaggerUI(options =>
        {
            options.RoutePrefix = "api/docs";
            options.DocumentTitle = "Lingo API";
            options.SwaggerEndpoint(DocumentPath, "Lingo API");
        });
    }
}
