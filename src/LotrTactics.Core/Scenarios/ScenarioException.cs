namespace LotrTactics.Core.Scenarios;

/// <summary>A scenario or a file it references is missing or invalid. The message says which file and why.</summary>
public sealed class ScenarioException : Exception
{
    public ScenarioException()
    {
    }

    public ScenarioException(string message)
        : base(message)
    {
    }

    public ScenarioException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
