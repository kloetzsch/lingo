using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Lingo.Api;

/// <param name="Id">Vom Client vergeben; dieselbe Id zählt nur einmal.</param>
/// <param name="Answer"><c>null</c> heißt „Weiß ich nicht“.</param>
public record AttemptRequest(Guid Id, int SentenceId, string? Answer, bool UsedTiles, bool IsRepeat);

public record AttemptResult(bool Correct, string Solution, IReadOnlyList<DiffPart> Diff);

public static class AttemptEndpoints
{
    public static void MapAttempts(this IEndpointRouteBuilder routes)
    {
        var attempts = routes.MapGroup("/api/attempts").WithTags(PracticeEndpoints.Tag);

        attempts.MapPost("/", async Task<Results<Ok<AttemptResult>, BadRequest, NotFound, Conflict>> (
            AttemptRequest request, LingoDbContext db, LocalCalendar calendar, TimeProvider time) =>
        {
            var answer = request.Answer is null ? null : LessonImport.Clean(request.Answer);
            if (answer is not null
                && (answer.Length > Sentence.MaxTextLength || WordSplitter.Split(answer).Length == 0))
            {
                return TypedResults.BadRequest();
            }

            var sentence = await LoadSentence(db, request.SentenceId);
            if (sentence is null)
            {
                return TypedResults.NotFound();
            }

            var result = await Evaluate(db, sentence, answer);
            // Dieselbe Id heißt: Die Antwort des Servers ging verloren. Dann nicht noch einmal
            // werten, sondern den gespeicherten Versuch ersetzen.
            var attempt = await db.Attempts.FindAsync(request.Id);
            if (attempt is null)
            {
                var progress = sentence.Progress.SingleOrDefault();
                attempt = new Attempt
                {
                    Id = request.Id,
                    IsRepeat = request.IsRepeat,
                    CreatedAt = time.GetUtcNow(),
                    StageBefore = progress?.Stage,
                    DueBefore = progress?.DueOn,
                };
                sentence.Attempts.Add(attempt);
            }
            else if (attempt.SentenceId != sentence.Id || attempt.AcceptedVariantId is not null)
            {
                return TypedResults.Conflict();
            }
            attempt.Answer = answer;
            attempt.Correct = result.Correct;
            attempt.UsedTiles = request.UsedTiles;
            UpdateProgress(sentence, attempt, calendar);
            await db.SaveChangesAsync();
            return TypedResults.Ok(result);
        })
            .WithName("submitAttempt")
            .WithSummary("Wertet eine Antwort; dieselbe Id zählt nur einmal");

        attempts.MapPost("/{id:guid}/accept", async Task<Results<NoContent, BadRequest, NotFound>> (
            Guid id, LingoDbContext db, LocalCalendar calendar) =>
        {
            var attempt = await db.Attempts.FindAsync(id);
            if (attempt is null)
            {
                return TypedResults.NotFound();
            }
            if (attempt.Answer is null)
            {
                return TypedResults.BadRequest();
            }
            if (attempt.Correct)
            {
                return TypedResults.NoContent();
            }

            var sentence = (await LoadSentence(db, attempt.SentenceId))!;
            await using var transaction = await db.Database.BeginTransactionAsync();
            var variant = LessonImport.AddVariant(sentence, attempt.Answer, VariantOrigin.Own);
            attempt.Correct = true;
            UpdateProgress(sentence, attempt, calendar);
            await db.SaveChangesAsync();
            // Die Id der Variante vergibt erst die Datenbank.
            attempt.AcceptedVariantId = variant?.Id;
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return TypedResults.NoContent();
        })
            .WithName("acceptAttempt")
            .WithSummary("„Meine Antwort war auch richtig“: speichert die Antwort als Übersetzung");

        attempts.MapDelete("/{id:guid}/accept", async Task<Results<NoContent, NotFound>> (
            Guid id, LingoDbContext db, LocalCalendar calendar) =>
        {
            var attempt = await db.Attempts.FindAsync(id);
            if (attempt is null)
            {
                return TypedResults.NotFound();
            }
            if (attempt.AcceptedVariantId is null)
            {
                return TypedResults.NoContent();
            }

            var sentence = (await LoadSentence(db, attempt.SentenceId))!;
            sentence.Variants.RemoveAll(variant => variant.Id == attempt.AcceptedVariantId);
            attempt.AcceptedVariantId = null;
            attempt.Correct = false;
            UpdateProgress(sentence, attempt, calendar);
            await db.SaveChangesAsync();
            return TypedResults.NoContent();
        })
            .WithName("undoAcceptAttempt")
            .WithSummary("Nimmt „Meine Antwort war auch richtig“ zurück");
    }

    private static Task<Sentence?> LoadSentence(LingoDbContext db, int id) =>
        db.Sentences
            .Include(sentence => sentence.Variants.OrderBy(variant => variant.Position))
            .Include(sentence => sentence.Progress)
            .AsSplitQuery()
            .SingleOrDefaultAsync(sentence => sentence.Id == id);

    private static async Task<AttemptResult> Evaluate(LingoDbContext db, Sentence sentence, string? answer)
    {
        if (answer is null)
        {
            return new AttemptResult(false, sentence.Variants[0].Text, []);
        }
        var knownWords = (await db.Variants.Select(variant => variant.Words).ToListAsync())
            .SelectMany(words => words)
            .Select(WordSplitter.Key)
            .ToHashSet();
        var check = AnswerChecker.Check(
            answer, sentence.Variants.Select(variant => variant.Words).ToList(), knownWords);
        return new AttemptResult(check.Correct, sentence.Variants[check.VariantIndex].Text, check.Diff);
    }

    /// <summary>
    /// Rechnet immer vom Stand vor dem Versuch und mit dessen Tag. So lässt sich die
    /// Wertung nachträglich ändern. Wiederholungen in derselben Einheit zählen nicht.
    /// </summary>
    private static void UpdateProgress(Sentence sentence, Attempt attempt, LocalCalendar calendar)
    {
        if (attempt.IsRepeat)
        {
            return;
        }
        var before = attempt is { StageBefore: { } stage, DueBefore: { } dueOn }
            ? new ProgressState(stage, dueOn)
            : null;
        var outcome = !attempt.Correct ? Outcome.Wrong
            : attempt.UsedTiles ? Outcome.CorrectWithTiles
            : Outcome.Correct;
        var next = LearningSchedule.Next(before, outcome, calendar.DateOf(attempt.CreatedAt));

        var progress = sentence.Progress.SingleOrDefault();
        if (progress is null)
        {
            progress = new Progress();
            sentence.Progress.Add(progress);
        }
        progress.Stage = next.Stage;
        progress.DueOn = next.DueOn;
    }
}
