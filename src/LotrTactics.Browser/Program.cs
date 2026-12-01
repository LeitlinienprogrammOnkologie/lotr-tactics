namespace LotrTactics.Browser;

/// <summary>
/// A WebAssembly app needs an entry point, but this project has nothing to do on its own: JavaScript creates the runtime
/// and calls <see cref="RunExports"/> without running it.
/// </summary>
public static class Program
{
    public static void Main()
    {
    }
}
