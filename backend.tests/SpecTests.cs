using System.Runtime.CompilerServices;

namespace Lingo.Api.Tests;

/// <summary>Wacht über die Spezifikation in /spec.</summary>
public class SpecTests
{
    // Ein anderes oder vertipptes Tag könnte ein Szenario aus beiden Läufen nehmen.
    [Fact]
    public void Nur_das_Tag_browser_ist_erlaubt()
    {
        var files = Directory.GetFiles(SpecFolder(), "*.feature", SearchOption.AllDirectories);
        Assert.NotEmpty(files);
        var tags = files.SelectMany(File.ReadLines)
            .Select(line => line.Trim())
            .Where(line => line.StartsWith('@'));
        Assert.All(tags, tag => Assert.Equal("@browser", tag));
    }

    private static string SpecFolder([CallerFilePath] string file = "") =>
        Path.Combine(Path.GetDirectoryName(file)!, "..", "spec");
}
