using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Lingo.Api;

public class VocabularyEntry
{
    public int Id { get; set; }

    [MaxLength(200)]
    public required string Term { get; set; }

    [MaxLength(200)]
    public required string Translation { get; set; }
}

public record CreateVocabularyEntry(
    [Required, MaxLength(200)] string Term,
    [Required, MaxLength(200)] string Translation);

public static class VocabularyEndpoints
{
    public static void MapVocabulary(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/vocabulary");

        group.MapGet("/", (LingoDbContext db) =>
            db.Vocabulary.AsNoTracking().OrderBy(entry => entry.Id).ToListAsync());

        group.MapPost("/", async (CreateVocabularyEntry request, LingoDbContext db) =>
        {
            var entry = new VocabularyEntry
            {
                Term = request.Term.Trim(),
                Translation = request.Translation.Trim(),
            };
            db.Vocabulary.Add(entry);
            await db.SaveChangesAsync();
            return TypedResults.Created((string?)null, entry);
        });

        group.MapDelete("/{id:int}", async Task<IResult> (int id, LingoDbContext db) =>
            await db.Vocabulary.Where(entry => entry.Id == id).ExecuteDeleteAsync() == 0
                ? TypedResults.NotFound()
                : TypedResults.NoContent());
    }
}
