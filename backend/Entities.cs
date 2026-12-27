using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Lingo.Api;

[Index(nameof(TitleKey), IsUnique = true)]
public class Lesson
{
    public const int MaxTitleLength = 200;

    public int Id { get; set; }

    [MaxLength(MaxTitleLength)]
    public required string Title { get; set; }

    /// <summary>Titel in Kleinbuchstaben; daran wird eine Lektion beim Import wiedererkannt.</summary>
    [MaxLength(MaxTitleLength)]
    public required string TitleKey { get; set; }

    [MaxLength(10)]
    public string Language { get; set; } = "nl";

    public List<Sentence> Sentences { get; set; } = [];
}

[Index(nameof(LessonId), nameof(Source), IsUnique = true)]
public class Sentence
{
    public const int MaxTextLength = 500;

    public int Id { get; set; }

    public int LessonId { get; set; }

    public Lesson Lesson { get; set; } = null!;

    public int Position { get; set; }

    /// <summary>Der deutsche Satz.</summary>
    [MaxLength(MaxTextLength)]
    public required string Source { get; set; }

    public List<Variant> Variants { get; set; } = [];

    /// <summary>Höchstens ein Eintrag je Richtung; keiner heißt: noch nie geübt.</summary>
    public List<Progress> Progress { get; set; } = [];

    public List<Attempt> Attempts { get; set; } = [];
}

public enum VariantOrigin { Import, Own }

/// <summary>Eine erlaubte Übersetzung. Position 0 ist die angezeigte Hauptlösung.</summary>
public class Variant
{
    public int Id { get; set; }

    public int SentenceId { get; set; }

    public int Position { get; set; }

    [MaxLength(Sentence.MaxTextLength)]
    public required string Text { get; set; }

    public required string[] Words { get; set; }

    public VariantOrigin Origin { get; set; }
}

public static class Directions
{
    public const string GermanToDutch = "de-nl";
}

[PrimaryKey(nameof(SentenceId), nameof(Direction))]
public class Progress
{
    public int SentenceId { get; set; }

    [MaxLength(10)]
    public string Direction { get; set; } = Directions.GermanToDutch;

    public int Stage { get; set; }

    public DateOnly DueOn { get; set; }
}

public class Attempt
{
    /// <summary>Vom Client vergeben, damit ein erneut gesendeter Versuch nur einmal zählt.</summary>
    public Guid Id { get; set; }

    public int SentenceId { get; set; }

    [MaxLength(10)]
    public string Direction { get; set; } = Directions.GermanToDutch;

    /// <summary><c>null</c> heißt „Weiß ich nicht“.</summary>
    [MaxLength(Sentence.MaxTextLength)]
    public string? Answer { get; set; }

    public bool Correct { get; set; }

    public bool UsedTiles { get; set; }

    public bool IsRepeat { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public int? StageBefore { get; set; }

    public DateOnly? DueBefore { get; set; }

    /// <summary>Variante, die durch „Meine Antwort war auch richtig“ entstanden ist.</summary>
    public int? AcceptedVariantId { get; set; }
}
