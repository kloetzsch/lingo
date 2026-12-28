using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Lingo.Api;

public record LessonSummary(int Id, string Title, int SentenceCount, int DueCount, int NewCount);

public record LessonSentence(int Id, string Source, List<string> Variants);

public record ImportRequest(string? Json);

public static class LessonEndpoints
{
    private const string Tag = "Lessons";

    public static void MapLessons(this IEndpointRouteBuilder routes)
    {
        var lessons = routes.MapGroup("/api/lessons").WithTags(Tag);

        lessons.MapGet("/", (LingoDbContext db, LocalCalendar calendar) =>
        {
            var today = calendar.Today;
            return db.Lessons
                .OrderBy(lesson => lesson.Title)
                .Select(lesson => new LessonSummary(
                    lesson.Id,
                    lesson.Title,
                    lesson.Sentences.Count,
                    lesson.Sentences.Count(sentence =>
                        sentence.Progress.Any(progress => progress.DueOn <= today)),
                    lesson.Sentences.Count(sentence => !sentence.Progress.Any())))
                .ToListAsync();
        })
            .WithName("listLessons")
            .WithSummary("Alle Lektionen mit der Zahl fälliger und neuer Sätze");

        lessons.MapGet("/{id:int}/sentences", async Task<Results<Ok<List<LessonSentence>>, NotFound>> (
            int id, LingoDbContext db) =>
            await db.Lessons.AnyAsync(lesson => lesson.Id == id)
                ? TypedResults.Ok(await db.Sentences
                    .Where(sentence => sentence.LessonId == id)
                    .OrderBy(sentence => sentence.Position)
                    .Select(sentence => new LessonSentence(
                        sentence.Id,
                        sentence.Source,
                        sentence.Variants
                            .OrderBy(variant => variant.Position)
                            .Select(variant => variant.Text)
                            .ToList()))
                    .ToListAsync())
                : TypedResults.NotFound())
            .WithName("getLessonSentences")
            .WithSummary("Sätze einer Lektion mit allen Übersetzungen");

        lessons.MapPost("/preview", async (ImportRequest request, LingoDbContext db) =>
            await Prepare(request, db))
            .WithName("previewImport")
            .WithSummary("Prüft das JSON einer Lektion und zeigt, was der Import ändern würde");

        lessons.MapPost("/import", async Task<Results<Ok<ImportReport>, BadRequest<ImportReport>>> (
            ImportRequest request, LingoDbContext db) =>
        {
            var report = await Prepare(request, db);
            if (report.Errors.Count > 0)
            {
                return TypedResults.BadRequest(report);
            }
            await db.SaveChangesAsync();
            return TypedResults.Ok(report);
        })
            .WithName("importLesson")
            .WithSummary("Legt eine Lektion an oder ergänzt eine vorhandene; bei Fehlern im JSON bleibt alles unverändert");

        lessons.MapDelete("/{id:int}", async Task<Results<NoContent, NotFound>> (int id, LingoDbContext db) =>
            await db.Lessons.Where(lesson => lesson.Id == id).ExecuteDeleteAsync() == 0
                ? TypedResults.NotFound()
                : TypedResults.NoContent())
            .WithName("deleteLesson")
            .WithSummary("Löscht eine Lektion mit allen Sätzen und dem Lernstand");

        routes.MapDelete("/api/sentences/{id:int}", async Task<Results<NoContent, NotFound>> (int id, LingoDbContext db) =>
            await db.Sentences.Where(sentence => sentence.Id == id).ExecuteDeleteAsync() == 0
                ? TypedResults.NotFound()
                : TypedResults.NoContent())
            .WithTags(Tag)
            .WithName("deleteSentence")
            .WithSummary("Löscht einen Satz mit seinem Lernstand");
    }

    private static async Task<ImportReport> Prepare(ImportRequest request, LingoDbContext db)
    {
        var (lesson, errors, warnings) = LessonImport.Parse(request.Json ?? "");
        return lesson is null
            ? new ImportReport(null, false, 0, 0, 0, errors, warnings)
            : await LessonImport.Merge(db, lesson, warnings);
    }
}
