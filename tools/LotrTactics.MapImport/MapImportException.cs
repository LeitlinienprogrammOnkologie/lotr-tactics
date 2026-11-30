namespace LotrTactics.MapImport;

/// <summary>The import recipe or a layer it needs is missing or wrong. The message says which and why.</summary>
public sealed class MapImportException : Exception
{
    public MapImportException()
    {
    }

    public MapImportException(string message)
        : base(message)
    {
    }

    public MapImportException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
