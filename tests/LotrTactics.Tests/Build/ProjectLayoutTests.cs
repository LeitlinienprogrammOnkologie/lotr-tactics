using System.Xml.Linq;
using LotrTactics.Core.Randomness;

namespace LotrTactics.Tests.Build;

/// <summary>The layout rules of ADR-0004: a headless core that knows neither the CLI nor Godot.</summary>
public class ProjectLayoutTests
{
    private const string CoreProject = "src/LotrTactics.Core/LotrTactics.Core.csproj";

    [Fact]
    public void TheCoreDeclaresNoReferenceToTheCli()
    {
        Assert.DoesNotContain(References(CoreProject), r => r.Contains("Cli", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void TheCoreAssemblyLoadsNeitherTheCliNorGodot()
    {
        string cli = typeof(LotrTactics.Cli.Program).Assembly.GetName().Name!;
        var referenced = typeof(KeyedRandom).Assembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty).ToList();

        Assert.DoesNotContain(cli, referenced);
        Assert.DoesNotContain(referenced, name => name.StartsWith("Godot", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void NoProjectInTheSolutionReferencesGodot()
    {
        var projects = SolutionProjects();

        Assert.Contains(CoreProject, projects);
        Assert.All(projects, p => Assert.DoesNotContain(References(p), r => r.Contains("Godot", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void TheBannedCallProbeIsKeptOutOfTheSolution()
    {
        Assert.DoesNotContain(SolutionProjects(), p => p.Contains("banned-call-probe", StringComparison.OrdinalIgnoreCase));
    }

    private static List<string> SolutionProjects() =>
        XDocument.Load(RepoPaths.At(RepoPaths.SolutionFile))
            .Descendants("Project")
            .Select(p => (string)p.Attribute("Path")!)
            .ToList();

    /// <summary>A project's SDK and everything it references: projects, packages and assemblies.</summary>
    private static List<string> References(string project)
    {
        var root = XDocument.Load(RepoPaths.At(project)).Root!;
        return root.Descendants()
            .Where(e => e.Name.LocalName is "ProjectReference" or "PackageReference" or "Reference")
            .Select(e => (string?)e.Attribute("Include") ?? string.Empty)
            .Append((string?)root.Attribute("Sdk") ?? string.Empty)
            .ToList();
    }
}
