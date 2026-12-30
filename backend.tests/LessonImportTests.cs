namespace Lingo.Api.Tests;

public class LessonImportTests
{
    [Fact]
    public void Entfernt_Steuerzeichen_die_die_Datenbank_ablehnt()
    {
        var (lesson, _, _) = LessonImport.Parse("""{"title":"T","sentences":[{"de":"a\u0000 b","nl":["c"]}]}""");
        Assert.Equal("a b", lesson!.Sentences.Single().Source);
    }

    [Fact]
    public void Fuehrt_doppelte_Saetze_zusammen()
    {
        var (lesson, errors, warnings) = LessonImport.Parse(
            """{"title":"T","sentences":[{"de":"a","nl":["b"]},{"de":"a","nl":["B.","c"]}]}""");
        Assert.Empty(errors);
        Assert.Equal(["b", "c"], lesson!.Sentences.Single().Variants);
        Assert.Contains("„a“ kommt mehrfach vor, die Übersetzungen wurden zusammengeführt.", warnings);
    }
}
