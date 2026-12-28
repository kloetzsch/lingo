using System.Runtime.CompilerServices;
using Gherkin;
using Gherkin.Ast;

namespace Lingo.Api.Tests;

/// <summary>Wacht über die Spezifikation in /spec.</summary>
public class SpecTests
{
    // Ein anderes oder vertipptes Tag könnte ein Szenario aus beiden Läufen nehmen.
    [Fact]
    public void Nur_das_Tag_browser_ist_erlaubt() => AssertNoProblems((file, feature) =>
        Tags(feature)
            .Where(tag => tag.Name != "@browser")
            .Select(tag => At(file, tag.Location, $"Das Tag {tag.Name} ist nicht erlaubt, nur @browser.")));

    // Unfertiges liefe leer oder gar nicht und gälte trotzdem als erfüllt.
    [Fact]
    public void Kein_Szenario_ist_unfertig() => AssertNoProblems(Gaps);

    private static IEnumerable<string> Gaps(string file, Feature feature)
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
        foreach (var scenario in Scenarios(feature))
        {
            if (!scenario.Steps.Any())
            {
                yield return At(file, scenario.Location, $"„{scenario.Name}“ hat keine Schritte.");
            }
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
    private static IEnumerable<Scenario> Scenarios(Feature feature) => feature.Children
        .SelectMany(child => child is Rule rule ? rule.Children : [child])
        .OfType<Scenario>();

    private static IEnumerable<Tag> Tags(Feature feature) => feature.Tags
        .Concat(feature.Children.OfType<Rule>().SelectMany(rule => rule.Tags))
        .Concat(Scenarios(feature).SelectMany(scenario =>
            scenario.Tags.Concat(scenario.Examples.SelectMany(examples => examples.Tags))));

    private static string At(string file, Location location, string problem) =>
        $"{file}:{location.Line}: {problem}";

    private static void AssertNoProblems(Func<string, Feature, IEnumerable<string>> check)
    {
        var folder = SpecFolder();
        var files = Directory.GetFiles(folder, "*.feature", SearchOption.AllDirectories);
        Assert.NotEmpty(files);
        var problems = files.Order().SelectMany(path =>
        {
            var file = Path.GetRelativePath(Path.Combine(folder, ".."), path);
            var feature = new Parser().Parse(path).Feature;
            return feature is null ? [$"{file}:1: Die Datei hat keine Funktionalität."] : check(file, feature);
        }).ToList();
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    private static string SpecFolder([CallerFilePath] string file = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "..", "spec"));
}
