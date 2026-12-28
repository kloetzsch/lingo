using System.Net;
using System.Net.Http.Json;

namespace Lingo.Api.Tests;

public class PracticeEndpointTests : ApiTest
{
    private record UnitDto(string? Title, UnitSentenceDto[] Sentences);

    private record UnitSentenceDto(int Id, string Source, bool IsNew);

    [Fact]
    public async Task Einheit_einer_Lektion()
    {
        var id = await ImportLesson("Eins", ("a", ["x"]), ("b", ["y"]));
        await ImportLesson("Zwei", ("c", ["z"]));

        var unit = await Unit($"?lessonId={id}");

        Assert.Equal("Eins", unit.Title);
        Assert.Equal(["a", "b"], unit.Sentences.Select(sentence => sentence.Source).Order());
    }

    [Fact]
    public async Task Zufaellige_Einheit_mischt_Lektionen()
    {
        await ImportLesson("Eins", ("a", ["x"]));
        await ImportLesson("Zwei", ("c", ["z"]));

        var unit = await Unit("");

        Assert.Null(unit.Title);
        Assert.Equal(["a", "c"], unit.Sentences.Select(sentence => sentence.Source).Order());
    }

    [Fact]
    public async Task Einheit_kennzeichnet_neue_Saetze()
    {
        await ImportLesson("Eins", ("a", ["Ik wil thee."]), ("b", ["Wij drinken koffie."]));
        var practiced = (await Unit("")).Sentences.Single(sentence => sentence.Source == "a");
        var response = await Client.PostAsJsonAsync(
            "/api/attempts", new AttemptRequest(Guid.NewGuid(), practiced.Id, null, false, false));
        response.EnsureSuccessStatusCode();

        var sentences = (await Unit("")).Sentences;

        Assert.False(sentences.Single(sentence => sentence.Source == "a").IsNew);
        Assert.True(sentences.Single(sentence => sentence.Source == "b").IsNew);
    }

    [Fact]
    public async Task Ohne_Lektionen_leer() => Assert.Empty((await Unit("")).Sentences);

    [Fact]
    public async Task Unbekannte_Ids()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync("/api/units?lessonId=99")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync("/api/sentences/99/tiles")).StatusCode);
    }

    [Fact]
    public async Task Kacheln_eines_Satzes()
    {
        await ImportLesson("Eins", ("a", ["Ik wil thee."]), ("b", ["Wij drinken koffie."]));
        var sentence = (await Unit("")).Sentences.Single(sentence => sentence.Source == "a");

        var tiles = await Client.GetFromJsonAsync<string[]>($"/api/sentences/{sentence.Id}/tiles");

        // Wie viele falsche Kacheln dazukommen, ist Zufall.
        string[] wrong = ["drinken", "koffie", "wij"];
        Assert.Equal(["ik", "thee", "wil"], tiles!.Except(wrong).Order(StringComparer.Ordinal));
    }

    private async Task<UnitDto> Unit(string query) =>
        (await Client.GetFromJsonAsync<UnitDto>("/api/units" + query))!;
}
