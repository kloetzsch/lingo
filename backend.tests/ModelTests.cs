using Microsoft.EntityFrameworkCore;

namespace Lingo.Api.Tests;

public class ModelTests : ApiTest
{
    [Fact]
    public async Task Loeschen_einer_Lektion_entfernt_alles()
    {
        await WithDb(async db =>
        {
            db.Lessons.Add(new Lesson
            {
                Title = "Test",
                TitleKey = "test",
                Sentences =
                [
                    new Sentence
                    {
                        Source = "Ich will Tee.",
                        Variants = [new Variant { Text = "Ik wil thee.", Words = ["Ik", "wil", "thee"] }],
                        Progress = [new Progress { Stage = 1, DueOn = new DateOnly(2027, 1, 11) }],
                        Attempts = [new Attempt { Id = Guid.NewGuid(), Answer = "Ik wil", CreatedAt = Time.GetUtcNow() }],
                    },
                ],
            });
            return await db.SaveChangesAsync();
        });
        var before = await Counts();
        Assert.Equal([1, 1, 1, 1, 1], before);

        await WithDb(db => db.Lessons.ExecuteDeleteAsync());

        var after = await Counts();
        Assert.Equal([0, 0, 0, 0, 0], after);
    }

    private Task<int[]> Counts() => WithDb(async db => new[]
    {
        await db.Lessons.CountAsync(),
        await db.Sentences.CountAsync(),
        await db.Variants.CountAsync(),
        await db.Progress.CountAsync(),
        await db.Attempts.CountAsync(),
    });
}
