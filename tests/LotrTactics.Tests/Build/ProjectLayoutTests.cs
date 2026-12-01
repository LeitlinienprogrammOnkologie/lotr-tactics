using System.Xml.Linq;
using LotrTactics.Core.Randomness;

namespace LotrTactics.Tests.Build;

/// <summary>
/// The layout rules of ADR-0004: a headless core that knows neither the CLI, nor the browser engine that runs it as
/// WebAssembly, nor Godot.
/// </summary>
public class ProjectLayoutTests
{
    private const string CoreProject = "src/LotrTactics.Core/LotrTactics.Core.csproj";
    private const string EngineProject = "src/LotrTactics.Web.Engine/LotrTactics.Web.Engine.csproj";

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
    public void TheCoreDeclaresNoReferenceToTheEngineNorAnythingWebAssemblySpecific()
    {
        var core = XDocument.Load(RepoPaths.At(CoreProject)).Root!;
        string[] webAssembly = ["Web.Engine", "WebAssembly", "JavaScript", "browser-wasm", "Blazor"];

        Assert.All(webAssembly, w => Assert.DoesNotContain(References(CoreProject), r => r.Contains(w, StringComparison.OrdinalIgnoreCase)));
        Assert.DoesNotContain(core.Descendants(), e => e.Name.LocalName is "RuntimeIdentifier" or "RuntimeIdentifiers");
    }

    [Fact]
    public void TheCoreAssemblyLoadsNeitherTheEngineNorTheJavaScriptInterop()
    {
        var referenced = typeof(KeyedRandom).Assembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty).ToList();

        Assert.DoesNotContain("LotrTactics.Web.Engine", referenced);
        Assert.DoesNotContain(referenced, name => name.Contains("JavaScript", StringComparison.OrdinalIgnoreCase)
            || name.Contains("WebAssembly", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void TheEngineIsAWebAssemblyProjectInTheSolutionThatReferencesTheCore()
    {
        var engine = XDocument.Load(RepoPaths.At(EngineProject)).Root!;

        Assert.Contains(EngineProject, SolutionProjects());
        Assert.Equal("Microsoft.NET.Sdk.WebAssembly", (string?)engine.Attribute("Sdk"));
        Assert.Equal("browser-wasm", engine.Descendants().Single(e => e.Name.LocalName == "RuntimeIdentifier").Value);
        Assert.Contains(References(EngineProject), r => r.EndsWith("LotrTactics.Core.csproj", StringComparison.Ordinal));
    }

    [Fact]
    public void NoProjectButTheEngineReferencesIt()
    {
        Assert.All(SolutionProjects().Where(p => p != EngineProject),
            p => Assert.DoesNotContain(References(p), r => r.Contains("Web.Engine", StringComparison.OrdinalIgnoreCase)));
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
