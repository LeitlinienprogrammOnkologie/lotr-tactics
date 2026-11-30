namespace LotrTactics.Core.Placements;

/// <summary>Fate's inputs for a run cannot be made in its scenario, for example because they go over the fate budget.</summary>
public sealed class FateException : Exception
{
    public FateException()
    {
    }

    public FateException(string message)
        : base(message)
    {
    }

    public FateException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
