using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Items;

namespace LotrTactics.Core.Runs;

/// <summary>The lure of items in a run (design §5).</summary>
public sealed partial class Run
{
    private readonly List<LureAttempt> _lureAttempts = [];

    /// <summary>Every attempt to take an item from a companion so far, in the order they were made.</summary>
    public IReadOnlyList<LureAttempt> LureAttempts => _lureAttempts;

    /// <summary>
    /// The goals to acquire an item that the lures of items give <paramref name="character"/> now (<see cref="Lures"/>),
    /// in the scenario's order of items. They come on top of the goals the scenario gives them.
    /// </summary>
    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public IReadOnlyList<AcquireItemGoal> LureGoalsOf(string character)
    {
        _ = Scenario.Character(character);
        return [.. Pulls().Where(p => string.Equals(p.Character, character, StringComparison.Ordinal)).Select(p => p.Goal)];
    }

    private List<Pull> Pulls() => Lures.Pulls(Scenario, _companies, _states, _pools, _items);

    /// <summary>
    /// Settles the day's attempts to take an item from a companion (<see cref="Lures.Attempts"/>), and writes each one,
    /// followed by the item changing hands if it did. Both are known to the factions of those travelling together.
    /// </summary>
    private void SettleLures()
    {
        foreach (var attempt in Lures.Attempts(Scenario, _companies, _states, _pools, _items, _goals, _random, Tick))
        {
            var knownTo = attempt.KnownTo.ToList();
            _lureAttempts.Add(attempt.Attempt);
            Write(
                Scenario.Templates.LureAttempt!,
                knownTo,
                (ChronicleSlots.Character, Scenario.Character(attempt.Attempt.Character).Name),
                (ChronicleSlots.Item, Scenario.Item(attempt.Attempt.Item).Name),
                (ChronicleSlots.Holder, Scenario.Character(attempt.Attempt.Holder).Name));
            if (attempt.Transfer is { } transfer)
            {
                Write(transfer, knownTo);
            }
        }
    }
}
