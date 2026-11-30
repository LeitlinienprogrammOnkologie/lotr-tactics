namespace LotrTactics.MapImport;

public static class Program
{
    public const int Success = 0;
    public const int ImportError = 1;
    public const int UsageError = 2;

    private const string Usage =
        """
        map-import: turns the fetched ME-GIS layers into a map of places and routes (design §5).

        Usage: map-import <recipe.import.json>

        The recipe names the layers, the places and the routes. The map goes where the recipe's
        "map" says; positions, which hold ME-GIS coordinates, go where its "positions" says, which
        must be a git-ignored folder. Running it again on the same layers gives the same files.

        """;

    public static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    /// <summary>Runs the import that <paramref name="args"/> asks for, writing to the given streams, and returns the exit code.</summary>
    public static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        if (args.Count == 0 || args[0] is "help" or "-h" or "--help")
        {
            output.Write(Usage);
            return Success;
        }

        if (args.Count > 1 || args[0].StartsWith('-'))
        {
            error.WriteLine("map-import takes one recipe file.");
            error.WriteLine();
            error.Write(Usage);
            return UsageError;
        }

        ImportResult result;
        try
        {
            result = MapImporter.Import(args[0]);
        }
        catch (MapImportException e)
        {
            error.WriteLine(e.Message);
            return ImportError;
        }

        Write(result.MapPath, result.MapJson);
        Write(result.PositionsPath, result.PositionsJson);
        foreach (string line in result.Report)
        {
            output.WriteLine(line);
        }

        return Success;
    }

    private static void Write(string path, string contents)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, contents);
    }
}
