namespace LotrTactics.Core.Batches;

/// <summary>The <paramref name="Count"/> consecutive seeds from <paramref name="First"/> up.</summary>
/// <exception cref="ArgumentOutOfRangeException">
/// <paramref name="Count"/> is below 1, or the range would go beyond the largest seed.
/// </exception>
public sealed record SeedRange(ulong First, int Count)
{
    public ulong First { get; } = First;

    public int Count { get; } = Checked(First, Count);

    /// <summary>The highest seed in the range.</summary>
    public ulong Last => First + (ulong)(Count - 1);

    /// <summary>The seeds from <see cref="First"/> up, in order.</summary>
    public IEnumerable<ulong> InOrder()
    {
        for (int i = 0; i < Count; i++)
        {
            yield return First + (ulong)i;
        }
    }

    /// <summary>
    /// The range shared out into <paramref name="count"/> ranges that follow one another, or into one for each seed if it
    /// has fewer seeds. Their sizes differ by at most one, with the longer ones first, so the same range and count always
    /// give the same blocks.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is below 1.</exception>
    public IReadOnlyList<SeedRange> InBlocks(int count)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        var blocks = new List<SeedRange>();
        ulong next = First;
        int left = Count;
        for (int blocksLeft = Math.Min(count, Count); blocksLeft > 0; blocksLeft--)
        {
            int size = ((left - 1) / blocksLeft) + 1;
            blocks.Add(new SeedRange(next, size));
            next += (ulong)size;
            left -= size;
        }

        return blocks;
    }

    private static int Checked(ulong first, int count)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1, nameof(Count));
        if ((ulong)(count - 1) > ulong.MaxValue - first)
        {
            throw new ArgumentOutOfRangeException(
                nameof(Count), count, $"{count} seeds from {first} up would go beyond the largest seed, {ulong.MaxValue}.");
        }

        return count;
    }
}
