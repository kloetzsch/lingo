namespace Lingo.Api;

public enum Outcome { Correct, CorrectWithTiles, Wrong }

public record ProgressState(int Stage, DateOnly DueOn);

/// <summary>Bestimmt, wann ein Satz wiederkommt.</summary>
public static class LearningSchedule
{
    // Abstand in Tagen für die Stufen 1 bis 5.
    private static readonly int[] Intervals = [1, 3, 7, 14, 30];

    /// <param name="before">Bisheriger Stand, <c>null</c> bei einem neuen Satz.</param>
    public static ProgressState Next(ProgressState? before, Outcome outcome, DateOnly today)
    {
        if (before is null)
        {
            return At(outcome == Outcome.Correct ? 2 : 1, today);
        }
        if (outcome == Outcome.Wrong)
        {
            var lower = At(Math.Max(before.Stage - 1, 1), today);
            // Vor der Fälligkeit geübt: Ein Fehler soll den Satz nicht nach hinten verschieben.
            return before.DueOn > today && before.DueOn < lower.DueOn
                ? lower with { DueOn = before.DueOn }
                : lower;
        }
        // Vor der Fälligkeit geübt: Sonst ließen sich die Abstände an einem Tag überspringen.
        if (before.DueOn > today)
        {
            return before;
        }
        return At(outcome == Outcome.Correct ? before.Stage + 1 : before.Stage, today);
    }

    private static ProgressState At(int stage, DateOnly today)
    {
        stage = Math.Min(stage, Intervals.Length);
        return new ProgressState(stage, today.AddDays(Intervals[stage - 1]));
    }
}
