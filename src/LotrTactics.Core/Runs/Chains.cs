namespace LotrTactics.Core.Runs;

/// <summary>
/// Indexes into a list, filed under names such as a place's id: those under one name make a chain, from the one filed last to
/// the one filed first. So a list filed from its end gives chains in its own order. Filing it anew takes no new lists.
/// </summary>
internal sealed class Chains
{
    /// <summary>The end of every chain, and what there is under a name nothing is filed under.</summary>
    public const int End = -1;

    private readonly Dictionary<string, int> _first = new(StringComparer.Ordinal);
    private int[] _next = [];

    /// <summary>Empties the chains, for a list of <paramref name="count"/> to be filed in them.</summary>
    public void Clear(int count)
    {
        _first.Clear();
        if (_next.Length < count)
        {
            _next = new int[count * 2];
        }
    }

    /// <summary>Files <paramref name="index"/> under <paramref name="name"/>, ahead of those already there. Each index is filed once.</summary>
    public void Add(string name, int index)
    {
        _next[index] = First(name);
        _first[name] = index;
    }

    public int First(string name) => _first.TryGetValue(name, out int first) ? first : End;

    /// <summary>The index after <paramref name="index"/> in its chain, or <see cref="End"/>.</summary>
    public int After(int index) => _next[index];
}
