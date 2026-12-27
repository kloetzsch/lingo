namespace Lingo.Api.Tests;

public class WordSplitterTests
{
    [Theory]
    [InlineData("Ik wil graag een tafel.", "Ik|wil|graag|een|tafel")]
    [InlineData("Zo'n foto's, hè?", "Zo'n|foto's|hè")]
    [InlineData("’s Avonds is ’t koud – echt!", "'s|Avonds|is|'t|koud|echt")]
    [InlineData("Hij zei: 'Kom maar.'", "Hij|zei|Kom|maar")]
    [InlineData("Stuur een e-mail…", "Stuur|een|e-mail")]
    [InlineData("  ?! ", "")]
    public void Zerlegt(string text, string expected) =>
        Assert.Equal(expected, string.Join('|', WordSplitter.Split(text)));

    [Fact]
    public void Vereinheitlicht_Unicode() =>
        Assert.Equal(WordSplitter.Split("één"), WordSplitter.Split("e\u0301e\u0301n"));

    [Fact]
    public void Key_und_Fold()
    {
        Assert.Equal("één", WordSplitter.Key("Één"));
        Assert.Equal("een", WordSplitter.Fold("Één"));
    }
}
