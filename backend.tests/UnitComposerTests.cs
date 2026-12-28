namespace Lingo.Api.Tests;

public class UnitComposerTests
{
    [Fact]
    public void Kacheln()
    {
        var sentence = Sentence("De man en de vrouw.", "De heer en de vrouw.");
        var other = Sentence("Een heer ziet veel kleine rode vogels.");

        var tiles = UnitComposer.Tiles(sentence, [sentence, other], new Random(1));

        Assert.InRange(tiles.Length, 5, 9);
        Assert.Equal(2, tiles.Count(tile => tile == "de"));
        Assert.All((string[])["de", "man", "en", "vrouw"], word => Assert.Contains(word, tiles));
        Assert.DoesNotContain("De", tiles);
        Assert.DoesNotContain("Een", tiles);
        Assert.DoesNotContain("heer", tiles);
    }

    private static Sentence Sentence(params string[] variants)
    {
        var sentence = new Sentence { Source = variants[0] };
        foreach (var text in variants)
        {
            LessonImport.AddVariant(sentence, text, VariantOrigin.Import);
        }
        return sentence;
    }
}
