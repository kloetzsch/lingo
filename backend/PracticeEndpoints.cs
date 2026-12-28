using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Lingo.Api;

/// <param name="Title"><c>null</c> bei einer zufälligen Einheit.</param>
public record Unit(string? Title, List<UnitSentence> Sentences);

/// <param name="IsNew">Noch nie geübt.</param>
public record UnitSentence(int Id, string Source, bool IsNew);

public static class PracticeEndpoints
{
    public const string Tag = "Practice";

    public static void MapPractice(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/units", async Task<Results<Ok<Unit>, NotFound>> (
            int? lessonId, LingoDbContext db, LocalCalendar calendar) =>
        {
            var title = await db.Lessons
                .Where(lesson => lesson.Id == lessonId)
                .Select(lesson => lesson.Title)
                .SingleOrDefaultAsync();
            if (lessonId is not null && title is null)
            {
                return TypedResults.NotFound();
            }

            var sentences = await db.Sentences
                .Where(sentence => lessonId == null || sentence.LessonId == lessonId)
                .Select(sentence => new
                {
                    sentence.Id,
                    sentence.Source,
                    sentence.Position,
                    DueOn = sentence.Progress.Select(progress => (DateOnly?)progress.DueOn).FirstOrDefault(),
                })
                .ToDictionaryAsync(sentence => sentence.Id);
            var unit = UnitComposer.Compose(
                sentences.Values.Select(sentence => new Candidate(sentence.Id, sentence.Position, sentence.DueOn)),
                calendar.Today,
                shuffleNew: lessonId is null,
                Random.Shared);
            return TypedResults.Ok(new Unit(
                title,
                unit.Select(id => new UnitSentence(id, sentences[id].Source, sentences[id].DueOn is null)).ToList()));
        })
            .WithTags(Tag)
            .WithName("getUnit")
            .WithSummary("Stellt eine Übungseinheit zusammen; ohne lessonId zufällig aus allen Lektionen");

        routes.MapGet("/api/sentences/{id:int}/tiles", async Task<Results<Ok<string[]>, NotFound>> (
            int id, LingoDbContext db) =>
        {
            var lesson = await db.Lessons
                .AsNoTracking()
                .Include(lesson => lesson.Sentences)
                .ThenInclude(sentence => sentence.Variants)
                .AsSplitQuery()
                .SingleOrDefaultAsync(lesson => lesson.Sentences.Any(sentence => sentence.Id == id));
            return lesson is null
                ? TypedResults.NotFound()
                : TypedResults.Ok(UnitComposer.Tiles(
                    lesson.Sentences.Single(sentence => sentence.Id == id), lesson.Sentences, Random.Shared));
        })
            .WithTags(Tag)
            .WithName("getTiles")
            .WithSummary("Wortkacheln zu einem Satz, darunter einige falsche");
    }
}
