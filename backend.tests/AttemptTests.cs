using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;

namespace Lingo.Api.Tests;

public class AttemptTests : ApiTest
{
    private const string Alternative = "Ik zou thee willen";
    private static readonly DateOnly Today = new(2027, 1, 10);

    private record ResultDto(bool Correct, string Solution, DiffDto[] Diff);

    private record DiffDto(string Kind, string? Expected, string? Given);

    [Fact]
    public async Task Richtig_setzt_Stufe_2()
    {
        var sentence = await NewSentence();
        var result = await Send(Request(sentence, "ik wil thee"));
        Assert.True(result.Correct);
        Assert.Equal((2, Today.AddDays(3)), await State(sentence));
    }

    [Fact]
    public async Task Mit_Kacheln_setzt_Stufe_1()
    {
        var sentence = await NewSentence();
        await Send(Request(sentence, "ik wil thee") with { UsedTiles = true });
        Assert.Equal((1, Today.AddDays(1)), await State(sentence));
    }

    [Fact]
    public async Task Falsch_zeigt_Abweichung_und_Loesung()
    {
        var sentence = await NewSentence();
        var result = await Send(Request(sentence, "ik wil koffie"));
        Assert.False(result.Correct);
        Assert.Equal("Ik wil thee.", result.Solution);
        Assert.Equal(new DiffDto("wrong", "thee", "koffie"), result.Diff[2]);
        Assert.Equal((1, Today.AddDays(1)), await State(sentence));
    }

    [Fact]
    public async Task Weiss_ich_nicht()
    {
        var sentence = await NewSentence();
        var result = await Send(Request(sentence, null));
        Assert.False(result.Correct);
        Assert.Equal("Ik wil thee.", result.Solution);
        Assert.Empty(result.Diff);
        Assert.Equal((1, Today.AddDays(1)), await State(sentence));
    }

    [Fact]
    public async Task Wiederholung_aendert_Lernstand_nicht()
    {
        var sentence = await NewSentence();
        await Send(Request(sentence, "ik wil"));
        await Send(Request(sentence, "ik wil thee") with { IsRepeat = true });
        Assert.Equal((1, Today.AddDays(1)), await State(sentence));
        Assert.Equal(2, await WithDb(db => db.Attempts.CountAsync()));
    }

    [Fact]
    public async Task Gleiche_Id_zaehlt_nur_einmal()
    {
        var sentence = await NewSentence(stage: 2);
        var request = Request(sentence, "ik wil thee");
        var first = await Send(request);
        var second = await Send(request);
        Assert.Equal((first.Correct, first.Solution), (second.Correct, second.Solution));
        Assert.Equal(first.Diff, second.Diff);
        Assert.Equal(1, await WithDb(db => db.Attempts.CountAsync()));
        Assert.Equal((3, Today.AddDays(7)), await State(sentence));
    }

    [Fact]
    public async Task Gleiche_Id_mit_neuer_Antwort_ersetzt_den_Versuch()
    {
        var sentence = await NewSentence(stage: 2);
        var request = Request(sentence, "ik wil koffie");
        await Send(request);

        Assert.True((await Send(request with { Answer = "ik wil thee" })).Correct);

        Assert.Equal("ik wil thee", await WithDb(db => db.Attempts.Select(attempt => attempt.Answer).SingleAsync()));
        Assert.Equal((3, Today.AddDays(7)), await State(sentence));
    }

    [Fact]
    public async Task Anerkennen_wertet_vom_Vorher_Stand()
    {
        var sentence = await NewSentence(stage: 3);
        var request = Request(sentence, Alternative);
        Assert.False((await Send(request)).Correct);

        await Accept(request);

        Assert.Equal((4, new DateOnly(2027, 1, 24)), await State(sentence));
        var variant = await WithDb(db => db.Variants.SingleAsync(variant => variant.Position == 1));
        Assert.Equal((Alternative, VariantOrigin.Own), (variant.Text, variant.Origin));
        Assert.True((await Send(Request(sentence, Alternative))).Correct);
    }

    [Fact]
    public async Task Anerkennen_nach_Mitternacht_rechnet_mit_dem_Tag_des_Versuchs()
    {
        var sentence = await NewSentence();
        var request = Request(sentence, Alternative);
        await Send(request);
        Time.Advance(TimeSpan.FromHours(13));
        await Accept(request);
        Assert.Equal((2, Today.AddDays(3)), await State(sentence));
    }

    [Fact]
    public async Task Anerkennen_mit_Kacheln()
    {
        var sentence = await NewSentence();
        var request = Request(sentence, Alternative) with { UsedTiles = true };
        await Send(request);
        await Accept(request);
        Assert.Equal((1, Today.AddDays(1)), await State(sentence));
    }

    [Fact]
    public async Task Doppeltes_Anerkennen()
    {
        var sentence = await NewSentence();
        var request = Request(sentence, Alternative);
        await Send(request);
        await Accept(request);
        await Accept(request);
        Assert.Equal(2, await WithDb(db => db.Variants.CountAsync()));
    }

    [Fact]
    public async Task Rueckgaengig_stellt_alles_wieder_her()
    {
        var sentence = await NewSentence(stage: 3);
        var request = Request(sentence, Alternative);
        await Send(request);
        await Accept(request);

        await UndoAccept(request);

        Assert.Equal(1, await WithDb(db => db.Variants.CountAsync()));
        Assert.Equal((1, Today.AddDays(1)), await State(sentence));
        Assert.False(await WithDb(db => db.Attempts.Select(attempt => attempt.Correct).SingleAsync()));
    }

    [Fact]
    public async Task Anerkennen_einer_Wiederholung()
    {
        var sentence = await NewSentence();
        await Send(Request(sentence, null));
        var request = Request(sentence, Alternative) with { IsRepeat = true };
        await Send(request);
        await Accept(request);
        Assert.Equal((1, Today.AddDays(1)), await State(sentence));
        Assert.Equal(2, await WithDb(db => db.Variants.CountAsync()));
        await UndoAccept(request);
        Assert.Equal((1, Today.AddDays(1)), await State(sentence));
        Assert.Equal(1, await WithDb(db => db.Variants.CountAsync()));
    }

    [Fact]
    public async Task Ungueltige_Anfragen()
    {
        var sentence = await NewSentence();
        Assert.Equal(HttpStatusCode.BadRequest, await Status(Request(sentence, " ?! ")));
        Assert.Equal(HttpStatusCode.BadRequest, await Status(Request(sentence, new string('x', 501))));
        Assert.Equal(HttpStatusCode.NotFound, await Status(Request(9999, "ik")));

        var unknown = await Client.PostAsync($"/api/attempts/{Guid.NewGuid()}/accept", null);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        var skipped = Request(sentence, null);
        await Send(skipped);
        var accept = await Client.PostAsync($"/api/attempts/{skipped.Id}/accept", null);
        Assert.Equal(HttpStatusCode.BadRequest, accept.StatusCode);
    }

    private static AttemptRequest Request(int sentenceId, string? answer) =>
        new(Guid.NewGuid(), sentenceId, answer, UsedTiles: false, IsRepeat: false);

    /// <param name="stage">0 für einen neuen Satz, sonst heute fällig auf dieser Stufe.</param>
    private async Task<int> NewSentence(int stage = 0)
    {
        await ImportLesson("T", ("Ich will Tee.", ["Ik wil thee."]));
        return await WithDb(async db =>
        {
            var id = await db.Sentences.Select(sentence => sentence.Id).SingleAsync();
            if (stage > 0)
            {
                db.Progress.Add(new Progress { SentenceId = id, Stage = stage, DueOn = Today });
                await db.SaveChangesAsync();
            }
            return id;
        });
    }

    private async Task<ResultDto> Send(AttemptRequest request)
    {
        var response = await Client.PostAsJsonAsync("/api/attempts", request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ResultDto>())!;
    }

    private async Task<HttpStatusCode> Status(AttemptRequest request) =>
        (await Client.PostAsJsonAsync("/api/attempts", request)).StatusCode;

    private async Task Accept(AttemptRequest request) => Assert.Equal(HttpStatusCode.NoContent,
        (await Client.PostAsync($"/api/attempts/{request.Id}/accept", null)).StatusCode);

    private async Task UndoAccept(AttemptRequest request) => Assert.Equal(HttpStatusCode.NoContent,
        (await Client.DeleteAsync($"/api/attempts/{request.Id}/accept")).StatusCode);

    private Task<(int, DateOnly)> State(int sentenceId) => WithDb(async db =>
    {
        var progress = await db.Progress.SingleAsync(progress => progress.SentenceId == sentenceId);
        return (progress.Stage, progress.DueOn);
    });
}
