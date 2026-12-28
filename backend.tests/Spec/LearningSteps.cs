using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Reqnroll;

namespace Lingo.Api.Tests;

[Binding]
public class LearningSteps(App app)
{
    private const string Source = "Ich will Tee.";
    private const string Solution = "Ik wil thee.";

    private int sentenceId;

    [Given("ein Satz ist heute nach {int} Tagen wieder fällig")]
    public async Task GivenDueSentence(int days)
    {
        // Jede Stufe hat ihren eigenen Abstand.
        var stage = Array.IndexOf([1, 3, 7, 14, 30], days) + 1;
        Assert.True(stage > 0, $"Keine Stufe hat den Abstand {days}.");
        await app.Import("Lernen", (Source, [Solution]));
        await app.SetProgress(Source, stage, app.Today);
        sentenceId = await app.Db(db => db.Sentences.Select(sentence => sentence.Id).SingleAsync());
    }

    [When("ich ihn ohne Hilfe richtig beantworte")]
    public async Task WhenAnsweredWithoutHelp()
    {
        var response = await app.Http.PostAsJsonAsync("/api/attempts",
            new AttemptRequest(Guid.NewGuid(), sentenceId, Solution, UsedTiles: false, IsRepeat: false));
        response.EnsureSuccessStatusCode();
    }

    [Then("ist er in {int} Tagen wieder fällig")]
    public async Task ThenDueIn(int days) =>
        Assert.Equal(app.Today.AddDays(days), await app.DueOn(Source));
}
