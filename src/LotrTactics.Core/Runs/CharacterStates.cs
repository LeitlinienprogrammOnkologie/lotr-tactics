using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// The state of every character in a run (design §5), and <see cref="Change"/>, the one way any of them changes. Every
/// character starts active. Whatever changes a state (an encounter, an escape, later an anchor, a drained pool or the
/// lure of an item) goes through <see cref="Change"/>, so the rules of the states table, where the character goes and
/// the record of changes are kept in one place.
/// </summary>
internal sealed class CharacterStates
{
    private readonly Scenario _scenario;
    private readonly Dictionary<string, Standing> _standings = new(StringComparer.Ordinal);
    private readonly List<StateChange> _changes = [];

    public CharacterStates(Scenario scenario)
    {
        _scenario = scenario;
        foreach (var character in scenario.Characters)
        {
            _standings.Add(character.Id, new Standing(CharacterState.Active, ForGood: false, Since: 0));
        }
    }

    /// <summary>Every change of state so far, in the order they happened.</summary>
    public IReadOnlyList<StateChange> Changes => _changes;

    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public CharacterState Of(string character) => StandingOf(character).State;

    /// <summary>The tick <paramref name="character"/> entered their state on: 0 for a character who has always been active.</summary>
    public int Since(string character) => StandingOf(character).Since;

    /// <summary>Whether <paramref name="character"/> acts (<see cref="StateRules.Acts"/>): only active characters do.</summary>
    public bool Acts(string character) => StateRules.Acts(Of(character));

    /// <summary>
    /// The side <paramref name="character"/> is on now: the side they start on, or the other side once they are
    /// corrupted (design §5).
    /// </summary>
    public Side SideOf(string character)
    {
        var side = _scenario.SideOf(character);
        return Of(character) == CharacterState.Corrupted ? side.Opposite() : side;
    }

    /// <summary>
    /// Changes <paramref name="character"/> to <paramref name="to"/> on <paramref name="tick"/>, if the states table allows
    /// it (<see cref="StateRules.CanChange"/>), and moves them to where that state puts them:
    /// <list type="bullet">
    /// <item>Subdued: out of their company and into <paramref name="by"/>'s, which holds them. With no
    /// <paramref name="by"/>, or if that company is gone (its own characters overcome in the same encounter), into a
    /// company of one where they stand, held by no one.</item>
    /// <item>Killed: out of every company.</item>
    /// <item>Active again after being subdued: out of the company that held them into a company of one where it stands.</item>
    /// <item>Any other change leaves them where they are.</item>
    /// </list>
    /// </summary>
    /// <param name="companies">The run's companies, which the change updates.</param>
    /// <param name="by">The id of the company on the other side of the change (<see cref="StateChange.By"/>), or null.</param>
    /// <param name="forGood">Whether the change can never be undone. Being killed always is.</param>
    /// <returns>The change, or null if it cannot happen, such as for a character who is already killed.</returns>
    /// <exception cref="ArgumentException"><paramref name="forGood"/> is set for a state that cannot be entered for good.</exception>
    public StateChange? Change(string character, CharacterState to, int tick, List<Company> companies, string? by = null, bool forGood = false)
    {
        var from = StandingOf(character);
        if (!StateRules.CanChange(from.State, from.ForGood, to))
        {
            return null;
        }

        if (forGood && !StateRules.CanBeForGood(to))
        {
            throw new ArgumentException($"A character cannot become {to} for good.", nameof(forGood));
        }

        string name = _scenario.Character(character).Name;
        switch (to)
        {
            case CharacterState.Subdued when by is not null && companies.Exists(c => string.Equals(c.Id, by, StringComparison.Ordinal)):
                CompanyChanges.JoinCompanyWithId(companies, character, by);
                break;
            case CharacterState.Subdued:
                CompanyChanges.SetApart(companies, character, name);
                break;
            case CharacterState.Killed:
                CompanyChanges.Drop(companies, character);
                break;
            case CharacterState.Active when from.State == CharacterState.Subdued:
                CompanyChanges.SetApart(companies, character, name);
                break;
        }

        var change = new StateChange(tick, character, from.State, to, by, forGood || StateRules.IsAlwaysForGood(to));
        _standings[character] = new Standing(to, change.ForGood, tick);
        _changes.Add(change);
        return change;
    }

    private Standing StandingOf(string character) =>
        _standings.TryGetValue(character, out var standing)
            ? standing
            : throw new KeyNotFoundException($"The scenario has no character '{character}'.");

    private sealed record Standing(CharacterState State, bool ForGood, int Since);
}
