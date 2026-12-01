using LotrTactics.Core.Chronicles;

namespace LotrTactics.Core.Runs;

/// <summary>Dominated characters in a run, and their going free (design §5, spec "Domination").</summary>
public sealed partial class Run
{
    /// <summary>
    /// The id of the character who dominates <paramref name="character"/> now, or null if no one does. A dominated
    /// character is subdued (<see cref="StateOf"/>).
    /// </summary>
    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public string? DominatorOf(string character) => _states.DominatorOf(character);

    /// <summary>
    /// Frees every dominated character whose dominator is no longer at their place at the end of the day
    /// (<see cref="Domination.OneTick"/>), and writes each freeing.
    /// </summary>
    private void SettleDominations()
    {
        foreach (var freeing in Domination.OneTick(Now))
        {
            Write(freeing);
        }
    }

    /// <summary>
    /// Writes a dominated character going free, with the place where they stood, known to their faction and their
    /// dominator's.
    /// </summary>
    private void Write(Freeing freeing)
    {
        string character = freeing.Change.Character;
        Write(
            Scenario.Templates.DominationEnds!,
            Scenario.InFactionOrder(new[] { _states.FactionOf(character), _states.FactionOf(freeing.Dominator) }.OfType<string>()),
            (ChronicleSlots.Character, Scenario.Character(character).Name),
            (ChronicleSlots.Dominator, Scenario.Character(freeing.Dominator).Name),
            (ChronicleSlots.Place, Scenario.Map.Place(freeing.Place).Name));
    }
}
