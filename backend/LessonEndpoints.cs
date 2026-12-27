using Microsoft.EntityFrameworkCore;

namespace Lingo.Api;

public record ImportRequest(string? Json);

public static class LessonEndpoints
{
    public static void MapLessons(this IEndpointRouteBuilder routes)
    {
        var lessons = routes.MapGroup("/api/lessons");

        lessons.MapGet("/", (LingoDbContext db, LocalCalendar calendar) =>
        {
            var today = calendar.Today;
            return db.Lessons
                .OrderBy(lesson => lesson.Title)
                .Select(lesson => new
                {
                    lesson.Id,
                    lesson.Title,
                    SentenceCount = lesson.Sentences.Count,
                    DueCount = lesson.Sentences.Count(sentence =>
                        sentence.Progress.Any(progress => progress.DueOn <= today)),
                    NewCount = lesson.Sentences.Count(sentence => !sentence.Progress.Any()),
                })
                .ToListAsync();
        });

        lessons.MapGet("/{id:int}/sentences", async Task<IResult> (int id, LingoDbContext db) =>
            await db.Lessons.AnyAsync(lesson => lesson.Id == id)
                ? TypedResults.Ok(await db.Sentences
                    .Where(sentence => sentence.LessonId == id)
                    .OrderBy(sentence => sentence.Position)
                    .Select(sentence => new
                    {
                        sentence.Id,
                        sentence.Source,
                        Variants = sentence.Variants
                            .OrderBy(variant => variant.Position)
                            .Select(variant => variant.Text)
                            .ToList(),
                    })
                    .ToListAsync())
                : TypedResults.NotFound());

        // Prüft das JSON und zeigt, was der Import ändern würde.
        lessons.MapPost("/preview", async (ImportRequest request, LingoDbContext db) =>
            await Prepare(request, db));

        lessons.MapPost("/import", async Task<IResult> (ImportRequest request, LingoDbContext db) =>
        {
            var report = await Prepare(request, db);
            if (report.Errors.Count > 0)
            {
                return TypedResults.BadRequest(report);
            }
            await db.SaveChangesAsync();
            return TypedResults.Ok(report);
        });

        lessons.MapDelete("/{id:int}", async Task<IResult> (int id, LingoDbContext db) =>
            await db.Lessons.Where(lesson => lesson.Id == id).ExecuteDeleteAsync() == 0
                ? TypedResults.NotFound()
                : TypedResults.NoContent());

        routes.MapDelete("/api/sentences/{id:int}", async Task<IResult> (int id, LingoDbContext db) =>
            await db.Sentences.Where(sentence => sentence.Id == id).ExecuteDeleteAsync() == 0
                ? TypedResults.NotFound()
                : TypedResults.NoContent());
    }

    private static async Task<ImportReport> Prepare(ImportRequest request, LingoDbContext db)
    {
        var (lesson, errors, warnings) = LessonImport.Parse(request.Json ?? "");
        return lesson is null
            ? new ImportReport(null, false, 0, 0, 0, errors, warnings)
            : await LessonImport.Merge(db, lesson, warnings);
    }
}
