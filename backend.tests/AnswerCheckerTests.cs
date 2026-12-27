namespace Lingo.Api.Tests;

public class AnswerCheckerTests
{
    private static readonly HashSet<string> Known = ["kopen", "lopen", "een", "de", "het"];

    [Theory]
    [InlineData("restaurant", "restuarant", true)]   // vertauscht
    [InlineData("verhaal", "verhal", true)]          // Buchstabe fehlt
    [InlineData("één", "een", true)]                 // Akzent, auch in kurzen Wörtern
    [InlineData("raam", "ram", false)]               // zu kurz
    [InlineData("wordt", "word", false)]
    [InlineData("werkt", "werk", false)]
    [InlineData("werkten", "werken", false)]
    [InlineData("pakten", "pakken", false)]
    [InlineData("antwoordden", "antwoorden", false)]
    [InlineData("antwoordde", "antwoorde", false)]
    [InlineData("gaven", "geven", false)]            // Zeitform durch anderen Vokal
    [InlineData("spraken", "spreken", false)]
    [InlineData("moesten", "moeten", false)]
    [InlineData("moeten", "moesten", false)]
    [InlineData("liggen", "leggen", false)]
    [InlineData("kunnen", "kennen", false)]
    [InlineData("drinken", "drimken", true)]         // Konsonant vertippt
    [InlineData("lopen", "kopen", false)]            // bekanntes anderes Wort
    [InlineData("restaurant", "restuarnat", false)]  // zwei Fehler
    public void Tippfehler(string expected, string given, bool typo) =>
        Assert.Equal(typo, AnswerChecker.IsTypo(expected, given, Known));

    [Fact]
    public void Gross_klein_und_Satzzeichen_sind_egal() =>
        Assert.True(Check("ik wil een tafel", "Ik wil een tafel.").Correct);

    [Fact]
    public void Falscher_Artikel_ist_falsch()
    {
        var result = Check("bij de raam", "bij het raam");
        Assert.False(result.Correct);
        Assert.Equal(new DiffPart(DiffKind.Wrong, "het", "de"), result.Diff[1]);
    }

    [Fact]
    public void Fehlendes_und_ueberzaehliges_Wort()
    {
        Assert.Contains(new DiffPart(DiffKind.Missing, "graag", null), Check("ik wil", "ik wil graag").Diff);
        Assert.Contains(new DiffPart(DiffKind.Extra, null, "graag"), Check("ik wil graag", "ik wil").Diff);
    }

    [Fact]
    public void Nimmt_die_naechstliegende_Variante() =>
        Assert.Equal(1, Check("ik zou een tafel willen", "ik wil graag een tafel", "ik zou een tafel willen").VariantIndex);

    [Fact]
    public void Gleichstand_nimmt_die_fruehere_Variante() =>
        Assert.Equal(0, Check("ik wil thee", "ik wil koffie", "ik wil water").VariantIndex);

    private static CheckResult Check(string answer, params string[] variants) =>
        AnswerChecker.Check(answer, variants.Select(WordSplitter.Split).ToList(), Known);
}
