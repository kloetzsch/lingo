namespace Lingo.Api.Tests;

public class LessonImportTests
{
    [Theory]
    [InlineData("kein json", "Das ist kein gültiges JSON.")]
    [InlineData("[]", "Erwartet wird ein Objekt mit \"title\" und \"sentences\".")]
    [InlineData("""{"sentences":[{"de":"a","nl":["b"]}]}""", "Der Titel fehlt.")]
    [InlineData("""{"title":"T","sentences":[]}""", "Die Lektion enthält keine Sätze.")]
    [InlineData("""{"title":"T","sentences":[{"de":" ","nl":["b"]}]}""", "Satz 1: Der deutsche Text fehlt.")]
    [InlineData("""{"title":"T","sentences":[{"de":"a","nl":["b"]},{"de":"c","nl":"d"}]}""", "Satz 2: \"nl\" muss eine Liste mit mindestens einer Übersetzung sein.")]
    [InlineData("""{"title":"T","sentences":[{"de":"a","nl":["?"]}]}""", "Satz 1: Eine Übersetzung ist leer.")]
    [InlineData("""{"title":"T","sentences":[null]}""", "Satz 1: Erwartet wird ein Objekt mit \"de\" und \"nl\".")]
    public void Meldet_Fehler(string json, string error) =>
        Assert.Contains(error, LessonImport.Parse(json).Errors);

    [Fact]
    public void Zu_lange_Texte()
    {
        var title = new string('x', 201);
        var text = new string('x', 501);
        Assert.Contains("Der Titel ist länger als 200 Zeichen.",
            LessonImport.Parse($$"""{"title":"{{title}}","sentences":[{"de":"a","nl":["b"]}]}""").Errors);
        Assert.Contains("Satz 1: Ein Text ist länger als 500 Zeichen.",
            LessonImport.Parse($$"""{"title":"T","sentences":[{"de":"{{text}}","nl":["b"]}]}""").Errors);
        Assert.Contains("Satz 1: Ein Text ist länger als 500 Zeichen.",
            LessonImport.Parse($$"""{"title":"T","sentences":[{"de":"a","nl":["{{text}}"]}]}""").Errors);
    }

    [Fact]
    public void Entfernt_Codeblock_und_ignoriert_Felder()
    {
        var (lesson, errors, _) = LessonImport.Parse(
            "```json\n{\"title\":\"T\",\"level\":\"B1\",\"sentences\":[{\"de\":\"a\",\"nl\":[\"b\"]}]}\n```");
        Assert.Empty(errors);
        Assert.Equal("T", lesson!.Title);
    }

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
