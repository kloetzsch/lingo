using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;

namespace Lingo.Api.Tests;

public class LessonEndpointTests : ApiTest
{
    private record LessonDto(int Id, string Title, int SentenceCount, int DueCount, int NewCount);

    private record SentenceDto(int Id, string Source, string[] Variants);

    [Fact]
    public async Task Vorschau_speichert_nichts()
    {
        var response = await Client.PostAsJsonAsync("/api/lessons/preview", LessonJson("T", ("a", ["b"])));

        var report = await response.Content.ReadFromJsonAsync<ImportReport>();
        Assert.Equal(("T", true, 1, 1, 0),
            (report!.Title, report.IsNew, report.SentenceCount, report.NewSentences, report.NewVariants));
        Assert.Empty(await Lessons());
    }

    [Fact]
    public async Task Import_legt_Saetze_mit_Woertern_an()
    {
        await ImportLesson("T", ("Ich will Tee.", ["Ik wil thee.", "Ik wil graag thee."]));

        var variants = await WithDb(db => db.Variants.OrderBy(variant => variant.Position).ToListAsync());
        Assert.Equal(["Ik wil thee.", "Ik wil graag thee."], variants.Select(variant => variant.Text));
        Assert.Equal(0, variants[0].Position);
        Assert.Equal(["Ik", "wil", "thee"], variants[0].Words);
    }

    [Fact]
    public async Task Erneuter_Import_ergaenzt()
    {
        var id = await ImportLesson("Im Restaurant", ("eins", ["een"]), ("zwei", ["twee"]));
        var due = new DateOnly(2027, 1, 20);
        await WithDb(async db =>
        {
            var sentence = await db.Sentences.SingleAsync(sentence => sentence.Source == "eins");
            db.Progress.Add(new Progress { SentenceId = sentence.Id, Stage = 4, DueOn = due });
            return await db.SaveChangesAsync();
        });

        var response = await Client.PostAsJsonAsync("/api/lessons/import",
            LessonJson("im restaurant", ("eins", ["één stuk", "een"]), ("drei", ["drie"])));

        var report = await response.Content.ReadFromJsonAsync<ImportReport>();
        Assert.Equal((false, 1, 1), (report!.IsNew, report.NewSentences, report.NewVariants));
        Assert.Equal("Im Restaurant", Assert.Single(await Lessons()).Title);
        var sentences = await Sentences(id);
        Assert.Equal(["eins", "zwei", "drei"], sentences.Select(sentence => sentence.Source));
        Assert.Equal(["een", "één stuk"], sentences[0].Variants);
        var progress = await WithDb(db => db.Progress.SingleAsync());
        Assert.Equal((4, due), (progress.Stage, progress.DueOn));
    }

    [Fact]
    public async Task Import_mit_Fehlern_speichert_nichts()
    {
        var response = await Client.PostAsJsonAsync("/api/lessons/import",
            LessonJson("T", ("a", ["b"]), ("c", [])));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotEmpty((await response.Content.ReadFromJsonAsync<ImportReport>())!.Errors);
        Assert.Empty(await Lessons());
    }

    [Fact]
    public async Task Hinweis_bei_wenig_Saetzen()
    {
        const string warning = "Die Lektion hat weniger als 15 Sätze, Einheiten werden kürzer.";
        (string, string[])[] first = [.. Enumerable.Range(1, 14).Select(i => ($"Satz {i}", new[] { $"zin {i}" }))];

        var small = await Client.PostAsJsonAsync("/api/lessons/import", LessonJson("T", first));
        Assert.Contains(warning, (await small.Content.ReadFromJsonAsync<ImportReport>())!.Warnings);

        var full = await Client.PostAsJsonAsync("/api/lessons/import", LessonJson("T", ("Satz 15", ["zin 15"])));
        Assert.Empty((await full.Content.ReadFromJsonAsync<ImportReport>())!.Warnings);
    }

    [Fact]
    public async Task Liste_zaehlt_faellige_und_neue()
    {
        var id = await ImportLesson("T", ("neu", ["a"]), ("heute", ["b"]), ("morgen", ["c"]));
        await WithDb(async db =>
        {
            foreach (var (source, day) in new[] { ("heute", 10), ("morgen", 11) })
            {
                var sentence = await db.Sentences.SingleAsync(sentence => sentence.Source == source);
                db.Progress.Add(new Progress { SentenceId = sentence.Id, Stage = 1, DueOn = new DateOnly(2027, 1, day) });
            }
            return await db.SaveChangesAsync();
        });

        Assert.Equal(new LessonDto(id, "T", 3, 1, 1), Assert.Single(await Lessons()));
    }

    [Fact]
    public async Task Loescht_Lektion_und_Satz()
    {
        var id = await ImportLesson("T", ("a", ["b"]), ("c", ["d"]));
        var sentence = (await Sentences(id))[0].Id;

        Assert.Equal(HttpStatusCode.NoContent, (await Client.DeleteAsync($"/api/sentences/{sentence}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.DeleteAsync($"/api/sentences/{sentence}")).StatusCode);
        Assert.Equal("c", Assert.Single(await Sentences(id)).Source);

        Assert.Equal(HttpStatusCode.NoContent, (await Client.DeleteAsync($"/api/lessons/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.DeleteAsync($"/api/lessons/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync($"/api/lessons/{id}/sentences")).StatusCode);
    }

    private async Task<LessonDto[]> Lessons() =>
        (await Client.GetFromJsonAsync<LessonDto[]>("/api/lessons"))!;

    private async Task<SentenceDto[]> Sentences(int lessonId) =>
        (await Client.GetFromJsonAsync<SentenceDto[]>($"/api/lessons/{lessonId}/sentences"))!;
}
