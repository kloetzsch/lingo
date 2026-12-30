using System.Net.Http.Json;
using Reqnroll;

namespace Lingo.Api.Tests;

/// <summary>Schritte für <c>spec/lernen</c> und das Anerkennen einer Antwort.</summary>
[Binding]
public class LearningSteps(App app, Exercise exercise)
{
    public const string Lesson = "Lernen";
    private const string Solution = "Ik wil thee.";
    private const string WrongAnswer = "Ik wil koffie.";

    private record ResultDto(bool Correct, string Solution, DiffDto[] Diff);

    private record DiffDto(string Kind, string? Expected, string? Given);

    /// <summary>Der letzte Versuch, seine Antwort und die Wertung.</summary>
    private AttemptRequest? attempt;
    private ResultDto? result;

    /// <summary>Das Wort, um das es in der Übersetzung geht.</summary>
    private string? word;

    [Given("die Übersetzung ist {string}")]
    public Task GivenTranslation(string translation) => GivenSentence(translation);

    [Given("die Übersetzungen sind {string} und {string}")]
    public Task GivenTranslations(string first, string second) => GivenSentence(first, second);

    [Given("in der Übersetzung kommt das Wort {string} vor")]
    public Task GivenWord(string expected)
    {
        word = expected;
        return GivenSentence(Around(expected));
    }

    [Given("das Wort {string} kommt in einer anderen Lektion vor")]
    public Task GivenWordElsewhere(string other) => app.Import("Andere Lektion", ("Anderswo.", [other]));

    [Given("ein Satz wurde noch nie geübt")]
    public Task GivenNewSentence() => GivenSentence(Solution);

    [Given("ein Satz ist heute nach {int} Tagen wieder fällig")]
    public Task GivenDueSentence(int interval) => GivenPracticedSentence(interval, dueIn: 0);

    [Given("ein Satz mit {int} Tagen Abstand ist seit {int} Tagen fällig")]
    public Task GivenOverdueSentence(int interval, int days) => GivenPracticedSentence(interval, dueIn: -days);

    [Given("ein Satz mit {int} Tagen Abstand ist erst in {int} Tag(en) wieder fällig")]
    public Task GivenLaterSentence(int interval, int days) => GivenPracticedSentence(interval, dueIn: days);

    [Given("in Deutschland ist es {int}:{int} Uhr")]
    public void GivenGermanTime(int hour, int minute)
    {
        // Die Zeitzone gehört zum Satz und kommt deshalb nicht aus der App.
        var germany = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
        var today = TimeZoneInfo.ConvertTime(app.Clock.GetUtcNow(), germany).Date;
        app.Clock.SetUtcNow(new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(
            today.AddHours(hour).AddMinutes(minute), germany)));
    }

    [When("ich {string} antworte")]
    public Task WhenAnswered(string answer) => Answer(answer);

    [When("ich stattdessen {string} schreibe")]
    public Task WhenWordReplaced(string typed) => Answer(Around(typed));

    [When("ich „Weiß ich nicht“ wähle")]
    public Task WhenSkipped() => Answer(null);

    [When("^ich ihn (ohne Hilfe richtig|mit Kacheln richtig|mit Kacheln falsch|falsch) beantworte$")]
    public Task WhenAnsweredLike(string how) => Answer(
        how.EndsWith("richtig", StringComparison.Ordinal) ? exercise.Translations[0] : WrongAnswer,
        usedTiles: how.StartsWith("mit Kacheln", StringComparison.Ordinal));

    [When("^ich ihn bei der Wiederholung am Ende der Einheit (richtig|falsch) beantworte$")]
    public Task WhenRepeated(string how) =>
        Answer(how == "richtig" ? exercise.Translations[0] : WrongAnswer, isRepeat: true);

    [When("ich ihn {int} Tage später ohne Hilfe richtig beantworte")]
    public Task WhenAnsweredLater(int days)
    {
        app.Clock.Advance(TimeSpan.FromDays(days));
        return Answer(exercise.Translations[0]);
    }

    [When("{int} Minuten vergehen")]
    public void WhenMinutesPass(int minutes) => app.Clock.Advance(TimeSpan.FromMinutes(minutes));

    [When("ich meine Antwort anerkenne")]
    public async Task WhenAccepted() =>
        (await app.Http.PostAsync($"/api/attempts/{attempt!.Id}/accept", null)).EnsureSuccessStatusCode();

    [When("ich das Anerkennen rückgängig mache")]
    public async Task WhenAcceptUndone() =>
        (await app.Http.DeleteAsync($"/api/attempts/{attempt!.Id}/accept")).EnsureSuccessStatusCode();

    [Then("ist die Antwort richtig")]
    public void ThenCorrect() => Assert.True(result!.Correct);

    [Then("ist die Antwort falsch")]
    public void ThenWrong() => Assert.False(result!.Correct);

    [Then("es wird keine Abweichung genannt")]
    public void ThenNoDeviation() => Assert.Empty(Deviations());

    [Then("{string} wird als Tippfehler für {string} angezeigt")]
    public void ThenTypo(string typed, string expected) =>
        Assert.Equal([new DiffDto("typo", expected, typed)], Deviations());

    [Then("als Abweichung wird genannt: {string} statt {string}")]
    public void ThenWrongWord(string given, string expected) =>
        Assert.Equal([new DiffDto("wrong", expected, given)], Deviations());

    [Then("als Abweichung wird genannt: {string} fehlt")]
    public void ThenMissingWord(string expected) =>
        Assert.Equal([new DiffDto("missing", expected, null)], Deviations());

    [Then("als Abweichung wird genannt: {string} ist zu viel")]
    public void ThenExtraWord(string given) =>
        Assert.Equal([new DiffDto("extra", null, given)], Deviations());

    [Then("als Lösung wird {string} gezeigt")]
    public void ThenSolution(string solution) => Assert.Equal(solution, result!.Solution);

    [Then("ist er in {int} Tag(en) wieder fällig")]
    public async Task ThenDueIn(int days) =>
        Assert.Equal(app.Today.AddDays(days), await app.DueOn(Exercise.Source));

    [Then("ist er heute fällig")]
    public async Task ThenDueToday()
    {
        await ThenDueIn(0);
        // Auch sichtbar: Die Übersicht zählt ihn als fällig …
        var lesson = Assert.Single(await app.Lessons());
        Assert.Equal(1, lesson.DueCount);
        // … und die Einheit zieht ihn neuen Sätzen vor. Ohne die Fälligkeit füllen diese die ganze Einheit.
        await app.Import(Lesson,
            [.. Enumerable.Range(1, UnitComposer.Size).Select(i => ($"Neu {i}", new[] { "zin" }))]);
        var unit = await app.Http.GetFromJsonAsync<Unit>($"/api/units?lessonId={lesson.Id}");
        Assert.Contains(unit!.Sentences, sentence => sentence.Id == exercise.SentenceId);
    }

    [Then("meine Antwort gilt künftig als richtig")]
    public async Task ThenAnswerCounts() => Assert.True(await AnswerAgain());

    [Then("meine Antwort gilt künftig als falsch")]
    public async Task ThenAnswerDoesNotCount() => Assert.False(await AnswerAgain());

    private async Task GivenSentence(params string[] translations)
    {
        await app.Import(Lesson, (Exercise.Source, translations));
        exercise.Translations = translations;
        exercise.SentenceId = await app.SentenceId(Exercise.Source);
    }

    private async Task GivenPracticedSentence(int interval, int dueIn)
    {
        // Jede Stufe hat ihren eigenen Abstand.
        var stage = Array.IndexOf([1, 3, 7, 14, 30], interval) + 1;
        Assert.True(stage > 0, $"Keine Stufe hat den Abstand {interval}.");
        await GivenSentence(Solution);
        await app.SetProgress(Exercise.Source, stage, app.Today.AddDays(dueIn));
    }

    private static string Around(string word) => $"Ik zie {word} daar.";

    private async Task Answer(string? answer, bool usedTiles = false, bool isRepeat = false)
    {
        attempt = new AttemptRequest(Guid.NewGuid(), exercise.SentenceId, answer, usedTiles, isRepeat);
        var response = await app.Http.PostAsJsonAsync("/api/attempts", attempt);
        response.EnsureSuccessStatusCode();
        result = await response.Content.ReadFromJsonAsync<ResultDto>();
    }

    /// <summary>Gibt die letzte Antwort noch einmal, ohne den Lernstand zu ändern.</summary>
    private async Task<bool> AnswerAgain()
    {
        await Answer(attempt!.Answer, isRepeat: true);
        return result!.Correct;
    }

    private IEnumerable<DiffDto> Deviations() => result!.Diff.Where(part => part.Kind != "equal");
}
