namespace Lingo.Api.Tests;

public class LessonImportTests
{
    [Fact]
    public void Entfernt_Steuerzeichen_die_die_Datenbank_ablehnt()
    {
        var (lesson, _, _) = LessonImport.Parse("""{"title":"T","sentences":[{"de":"a\u0000 b","nl":["c"]}]}""");
        Assert.Equal("a b", lesson!.Sentences.Single().Source);
    }
}
