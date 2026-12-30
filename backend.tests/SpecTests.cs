using System.Runtime.CompilerServices;
using Gherkin;
using Gherkin.Ast;

namespace Lingo.Api.Tests;

/// <summary>Wacht über die Spezifikation in /spec.</summary>
public class SpecTests
{
    // Ein anderes oder vertipptes Tag könnte ein Szenario aus beiden Läufen nehmen.
    [Fact]
    public void Nur_das_Tag_browser_ist_erlaubt() => AssertNoProblems((file, _, feature) =>
        Tags(feature)
            .Where(tag => tag.Name != "@browser")
            .Select(tag => At(file, tag.Location, $"Das Tag {tag.Name} ist nicht erlaubt, nur @browser.")));

    // Unfertiges liefe leer oder gar nicht und gälte trotzdem als erfüllt.
    [Fact]
    public void Kein_Szenario_ist_unfertig() => AssertNoProblems(Gaps);

    // Andere Dateien startet keiner der beiden Läufe, auch nicht „.Feature“.
    [Fact]
    public void In_spec_liegen_nur_Feature_Dateien()
    {
        var folder = SpecFolder();
        var others = Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
            .Where(path => !path.EndsWith(".feature", StringComparison.Ordinal))
            .Order()
            .Select(path => $"{Relative(folder, path)}: Die Datei endet nicht auf „.feature“ und läuft nie.");
        Assert.True(!others.Any(), string.Join(Environment.NewLine, others));
    }

    private static IEnumerable<string> Gaps(string file, string[] lines, Feature feature)
    {
        var rules = feature.Children.OfType<Rule>().ToList();
        if (rules.Count == 0)
        {
            yield return At(file, feature.Location, "Die Funktionalität hat keine Regel.");
        }
        foreach (var scenario in feature.Children.OfType<Scenario>())
        {
            yield return At(file, scenario.Location, $"„{scenario.Name}“ steht nicht unter einer Regel.");
        }
        foreach (var rule in rules.Where(rule => !rule.Children.OfType<Scenario>().Any()))
        {
            yield return At(file, rule.Location, $"Die Regel „{rule.Name}“ hat kein Szenario.");
        }

        var outline = new GherkinDialectProvider(feature.Language).DefaultDialect.ScenarioOutlineKeywords;

        // Auch die Grundlage: Sie verliert einen vertippten Schritt genauso wie ein Szenario.
        foreach (var container in Children(feature).OfType<StepsContainer>())
        {
            var name = container is Background ? "Die Grundlage" : $"„{container.Name}“";
            if (!container.Steps.Any())
            {
                yield return At(file, container.Location, $"{name} hat keine Schritte.");
            }
            // Ein vertippter erster Schritt gilt als Beschreibung. Von ihr unterscheidet ihn nur,
            // dass er direkt über dem nächsten Schritt steht.
            else if (!string.IsNullOrWhiteSpace(container.Description))
            {
                var above = container.Steps.First().Location.Line - 2;
                while (lines[above].TrimStart().StartsWith('#'))
                {
                    above--;
                }
                if (!string.IsNullOrWhiteSpace(lines[above]))
                {
                    yield return $"{file}:{above + 1}: „{lines[above].Trim()}“ läuft nicht mit. " +
                        "Ist das Wort für den Schritt vertippt? " +
                        "Nach einer Beschreibung muss eine Leerzeile stehen.";
                }
            }
        }

        foreach (var scenario in Scenarios(feature))
        {
            if (outline.Contains(scenario.Keyword) && !scenario.Examples.Any())
            {
                yield return At(file, scenario.Location, $"„{scenario.Name}“ hat keine Beispiele.");
            }
            foreach (var examples in scenario.Examples.Where(examples => !examples.TableBody.Any()))
            {
                yield return At(file, examples.Location, $"Die Beispiele von „{scenario.Name}“ haben keine Zeile.");
            }
        }
    }

    /// <summary>Alle Szenarien, auch die außerhalb einer Regel.</summary>
    private static IEnumerable<Scenario> Scenarios(Feature feature) => Children(feature).OfType<Scenario>();

    /// <summary>Alles unter der Funktionalität, statt der Regeln deren Inhalt.</summary>
    private static IEnumerable<IHasLocation> Children(Feature feature) => feature.Children
        .SelectMany(child => child is Rule rule ? rule.Children : [child]);

    private static IEnumerable<Tag> Tags(Feature feature) => feature.Tags
        .Concat(feature.Children.OfType<Rule>().SelectMany(rule => rule.Tags))
        .Concat(Scenarios(feature).SelectMany(scenario =>
            scenario.Tags.Concat(scenario.Examples.SelectMany(examples => examples.Tags))));

    private static string At(string file, Location location, string problem) =>
        $"{file}:{location.Line}: {problem}";

    private static string Relative(string folder, string path) =>
        Path.GetRelativePath(Path.Combine(folder, ".."), path);

    private static void AssertNoProblems(Func<string, string[], Feature, IEnumerable<string>> check)
    {
        var folder = SpecFolder();
        var files = Directory.GetFiles(folder, "*.feature", SearchOption.AllDirectories);
        Assert.NotEmpty(files);
        var problems = files.Order().SelectMany(path =>
        {
            var file = Relative(folder, path);
            var feature = new Parser().Parse(path).Feature;
            return feature is null
                ? [$"{file}:1: Die Datei hat keine Funktionalität."]
                : check(file, File.ReadAllLines(path), feature);
        }).ToList();
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    private static string SpecFolder([CallerFilePath] string file = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "..", "spec"));
}
