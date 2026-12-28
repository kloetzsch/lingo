using Microsoft.EntityFrameworkCore;

namespace Lingo.Api;

public static class PracticeEndpoints
{
    public static void MapPractice(this IEndpointRouteBuilder routes)
    {
        // Ohne lessonId: zufällige Einheit aus allen Lektionen.
        routes.MapGet("/api/units", async Task<IResult> (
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
            return TypedResults.Ok(new
            {
                Title = title,
                Sentences = unit.Select(id => new
                {
                    Id = id,
                    sentences[id].Source,
                    IsNew = sentences[id].DueOn is null,
                }),
            });
        });

        routes.MapGet("/api/sentences/{id:int}/tiles", async Task<IResult> (int id, LingoDbContext db) =>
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
        });
    }
}
