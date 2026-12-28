namespace Lingo.Api.Tests;

public class UnitComposerTests
{
    private static readonly DateOnly Today = new(2027, 1, 10);

    [Fact]
    public void Faellige_vor_neuen_vor_Auffuellsaetzen()
    {
        Candidate[] candidates =
        [
            .. Many(20, 10, i => Today.AddDays(1 + i)),
            .. Many(10, 5, _ => null),
            .. Many(0, 5, i => Today.AddDays(-i)),
        ];

        Assert.Equal([.. Enumerable.Range(0, 5), .. Enumerable.Range(10, 5), .. Enumerable.Range(20, 5)],
            Compose(candidates, shuffleNew: false).Order());
    }

    [Fact]
    public void Aelteste_Faellige_zuerst() =>
        Assert.Equal(Enumerable.Range(5, 15), Compose(Many(0, 20, i => Today.AddDays(-i)), false).Order());

    [Fact]
    public void Neue_in_Importreihenfolge() =>
        Assert.Equal(Enumerable.Range(0, 15), Compose(Many(0, 20, _ => null).Reverse(), false).Order());

    [Fact]
    public void Zufaellige_neue()
    {
        var unit = Compose(Many(0, 20, _ => null), shuffleNew: true);
        Assert.Equal(15, unit.Distinct().Count());
        Assert.NotEqual(Enumerable.Range(0, 15), unit.Order());
    }

    [Fact]
    public void Kleiner_Vorrat() => Assert.Equal(3, Compose(Many(0, 3, _ => null), false).Count);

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

    [Fact]
    public void Zahl_falscher_Kacheln_schwankt_zwischen_0_und_4()
    {
        var sentence = Sentence("Ik wil thee.");
        var other = Sentence("Een heer ziet veel kleine rode vogels.");
        var random = new Random(1);

        var wrongCounts = Enumerable.Range(0, 200)
            .Select(_ => UnitComposer.Tiles(sentence, [sentence, other], random).Length - 3);

        Assert.Equal([0, 1, 2, 3, 4], wrongCounts.Distinct().Order());
    }

    [Fact]
    public void Wenig_falsche_Kacheln()
    {
        var sentence = Sentence("Ik wil thee.");
        Assert.Equal(["ik", "thee", "wil"],
            UnitComposer.Tiles(sentence, [sentence], new Random(1)).Order(StringComparer.Ordinal));
    }

    private static List<int> Compose(IEnumerable<Candidate> candidates, bool shuffleNew) =>
        UnitComposer.Compose(candidates, Today, shuffleNew, new Random(1));

    private static IEnumerable<Candidate> Many(int firstId, int count, Func<int, DateOnly?> dueOn) =>
        Enumerable.Range(0, count).Select(i => new Candidate(firstId + i, firstId + i, dueOn(i)));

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
