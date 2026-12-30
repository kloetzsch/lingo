namespace Lingo.Api.Tests;

public class LearningScheduleTests
{
    private static readonly DateOnly Today = new(2027, 1, 10);

    [Theory]
    [InlineData(0, 0, Outcome.Correct, 2, 3)]
    [InlineData(0, 0, Outcome.CorrectWithTiles, 1, 1)]
    [InlineData(0, 0, Outcome.Wrong, 1, 1)]
    [InlineData(2, 0, Outcome.Correct, 3, 7)]
    [InlineData(3, -5, Outcome.Correct, 4, 14)]
    [InlineData(4, 0, Outcome.Correct, 5, 30)]
    [InlineData(5, 0, Outcome.Correct, 5, 30)]
    [InlineData(3, 0, Outcome.CorrectWithTiles, 3, 7)]
    [InlineData(5, 0, Outcome.Wrong, 4, 14)]
    [InlineData(4, -5, Outcome.Wrong, 3, 7)]
    [InlineData(1, 0, Outcome.Wrong, 1, 1)]
    [InlineData(3, 2, Outcome.Correct, 3, 2)]            // Auffüllsatz: unverändert
    [InlineData(3, 2, Outcome.CorrectWithTiles, 3, 2)]
    [InlineData(3, 5, Outcome.Wrong, 2, 3)]
    [InlineData(3, 2, Outcome.Wrong, 2, 2)]              // nie später als geplant
    [InlineData(1, 1, Outcome.Wrong, 1, 1)]
    public void Naechste_Stufe(int stage, int dueIn, Outcome outcome, int newStage, int newDueIn)
    {
        var before = stage == 0 ? null : new ProgressState(stage, Today.AddDays(dueIn));
        Assert.Equal(new ProgressState(newStage, Today.AddDays(newDueIn)),
            LearningSchedule.Next(before, outcome, Today));
    }
}
