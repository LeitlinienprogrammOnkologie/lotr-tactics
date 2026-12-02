namespace LotrTactics.Tests.Build;

internal static class RepoPaths
{
    public const string SolutionFile = "LotrTactics.slnx";

    /// <summary>The directory holding the solution file, found by walking up from the test assembly.</summary>
    public static string Root { get; } = FindRoot();

    public static string At(params string[] parts) => Path.Combine([Root, .. parts]);

    /// <summary>
    /// A path in the frozen slice <paramref name="slice"/>, such as "helms-deep", under tests/LotrTactics.Tests/Fixtures/.
    /// Each slice's folder is laid out as data/ is, in scenarios/, maps/, incidents/ and calendars/, and holds everything
    /// its scenario references.
    /// </summary>
    public static string Fixture(string slice, params string[] parts) => At(["tests", "LotrTactics.Tests", "Fixtures", slice, .. parts]);

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, SolutionFile)))
            {
                return dir.FullName;
            }
        }

        throw new DirectoryNotFoundException($"Could not find {SolutionFile} above '{AppContext.BaseDirectory}'.");
    }
}
