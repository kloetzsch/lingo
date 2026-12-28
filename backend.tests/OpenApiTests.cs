using System.Text.Json.Nodes;

namespace Lingo.Api.Tests;

/// <summary>Die OpenAPI ist der Vertrag mit dem Frontend und muss vollständig sein.</summary>
public class OpenApiTests : ApiTest
{
    // Neue Endpunkte hier ergänzen. Fehlen Statuscodes, gibt der Endpunkt vermutlich
    // IResult statt Results<…> zurück.
    [Fact]
    public async Task Vertrag_nennt_alle_Operationen_und_Antworten()
    {
        string[] expected =
        [
            "GET /api/lessons listLessons: 200",
            "GET /api/lessons/{id}/sentences getLessonSentences: 200 404",
            "POST /api/lessons/preview previewImport: 200",
            "POST /api/lessons/import importLesson: 200 400",
            "DELETE /api/lessons/{id} deleteLesson: 204 404",
            "DELETE /api/sentences/{id} deleteSentence: 204 404",
            "GET /api/units getUnit: 200 404",
            "GET /api/sentences/{id}/tiles getTiles: 200 404",
            "POST /api/attempts submitAttempt: 200 400 404 409",
            "POST /api/attempts/{id}/accept acceptAttempt: 204 400 404",
            "DELETE /api/attempts/{id}/accept undoAcceptAttempt: 204 404",
        ];

        var operations = Operations(await Contract()).Select(operation =>
            $"{operation.Name} {operation.Node["operationId"]}: "
            + string.Join(' ', operation.Node["responses"]!.AsObject().Select(response => response.Key).Order()));

        Assert.Equal(expected.Order(), operations.Order());
    }

    [Fact]
    public async Task Erfolgreiche_Antworten_mit_Inhalt_haben_ein_Schema()
    {
        foreach (var (name, node) in Operations(await Contract()))
        {
            if (node["responses"]!["200"] is { } ok)
            {
                Assert.True(ok["content"]?["application/json"]?["schema"] is not null, name);
            }
        }
    }

    [Fact]
    public async Task Jede_Operation_hat_eine_Beschreibung()
    {
        foreach (var (name, node) in Operations(await Contract()))
        {
            Assert.False(string.IsNullOrWhiteSpace((string?)node["summary"]), name);
        }
    }

    // Ohne servers nimmt Swagger die Adresse der Seite. nginx reicht den Port nicht weiter,
    // „Try it out“ liefe sonst auf Port 80.
    [Fact]
    public async Task Vertrag_nennt_keine_Server() => Assert.Null((await Contract())["servers"]);

    [Fact]
    public async Task Zahlen_sind_nur_Zahlen() =>
        Assert.Equal("integer", (string?)Schemas(await Contract())["AttemptRequest"]!["properties"]!["sentenceId"]!["type"]);

    [Fact]
    public async Task Vertrag_hat_keine_anonymen_Typen() =>
        Assert.DoesNotContain(Schemas(await Contract()), schema => schema.Key.StartsWith("AnonymousType"));

    [Fact]
    public async Task Swagger_Oberflaeche_ist_erreichbar() =>
        Assert.Contains("swagger-ui", await Client.GetStringAsync("/api/docs/index.html"));

    private async Task<JsonNode> Contract() =>
        JsonNode.Parse(await Client.GetStringAsync("/api/openapi.json"))!;

    private static JsonObject Schemas(JsonNode contract) => contract["components"]!["schemas"]!.AsObject();

    private static IEnumerable<(string Name, JsonNode Node)> Operations(JsonNode contract) =>
        from path in contract["paths"]!.AsObject()
        from operation in path.Value!.AsObject()
        select ($"{operation.Key.ToUpperInvariant()} {path.Key}", operation.Value!);
}
