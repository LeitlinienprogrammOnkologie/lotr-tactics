using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>Character states, encounters and escapes in a run (design §5, §9).</summary>
public sealed partial class Run
{
    /// <summary>Every change of a character's state so far, in the order they happened.</summary>
    public IReadOnlyList<StateChange> StateChanges => _states.Changes;

    /// <summary>The state <paramref name="character"/> is in now.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public CharacterState StateOf(string character) => _states.Of(character);

    /// <summary>The side <paramref name="character"/> is on now: the one they start on, or the other once corrupted.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public Side SideOf(string character) => _states.SideOf(character);

    /// <summary>
    /// Settles the day's encounters, then the escapes of characters subdued before today, and writes their entries. An
    /// encounter, the changes of state it brings and the items the winners take (each written after the change of state
    /// of the character it was taken from) are known to the factions of both companies' active characters. An
    /// escape is known to the escaper's faction and to the factions of the captors they got away from.
    /// </summary>
    private void SettleEncountersAndEscapes(List<Sighting> sightings)
    {
        foreach (var encounter in Encounters.OneTick(sightings, _companies, _states, _items, _pools, Scenario, _random, Tick))
        {
            Write(encounter);
        }

        foreach (var escape in Captivity.OneTick(_companies, _states, Scenario, _random, Tick))
        {
            Write(escape.Change, escape.HeldBy.Name, Scenario.InFactionOrder(Detection.FactionsOf(escape.HeldBy, Scenario, _states.Acts)));
        }
    }

    private void Write(Encounter encounter)
    {
        var map = Scenario.Map;
        var knownTo = encounter.KnownTo.ToList();
        switch (encounter.Spotted.Position)
        {
            case AtPlace at:
                Write(
                    Scenario.Templates.EncounterAtPlace!,
                    knownTo,
                    (ChronicleSlots.Searcher, encounter.Searcher.Name),
                    (ChronicleSlots.Company, encounter.Spotted.Name),
                    (ChronicleSlots.Place, map.Place(at.Place).Name));
                break;
            case OnRoute on:
                Write(
                    Scenario.Templates.EncounterOnRoute!,
                    knownTo,
                    (ChronicleSlots.Searcher, encounter.Searcher.Name),
                    (ChronicleSlots.Company, encounter.Spotted.Name),
                    (ChronicleSlots.From, map.Place(on.From).Name),
                    (ChronicleSlots.To, map.Place(on.To).Name));
                break;
            default:
                throw new NotSupportedException($"An encounter at a {encounter.Spotted.Position.GetType().Name} has no chronicle entry yet.");
        }

        foreach (var putOn in encounter.PutOns)
        {
            Write(putOn);
        }

        foreach (var change in encounter.Changes)
        {
            Write(change, encounter.NameOf(change.By!), knownTo);
            foreach (var transfer in encounter.Transfers.Where(t => string.Equals(t.From, change.Character, StringComparison.Ordinal)))
            {
                Write(transfer, knownTo);
            }
        }
    }

    /// <summary>Writes a change of state.</summary>
    /// <param name="by">
    /// The name of the company on the other side of the change (<see cref="StateChange.By"/>), or null if there is none,
    /// as for a will failing.
    /// </param>
    private void Write(StateChange change, string? by, List<string> knownTo)
    {
        var template = change switch
        {
            { To: CharacterState.Subdued } => Scenario.Templates.Subdued!,
            { To: CharacterState.Killed } => Scenario.Templates.Killed!,
            { From: CharacterState.Subdued, To: CharacterState.Active or CharacterState.Corrupted } => Scenario.Templates.Escape!,
            { To: CharacterState.Corrupted } => Scenario.Templates.Corrupted!,
            { To: CharacterState.GaveUp } => Scenario.Templates.GaveUp!,
            { To: CharacterState.Active } => Scenario.Templates.Restored!,
            _ => throw new NotSupportedException($"A change from {change.From} to {change.To} has no chronicle entry yet."),
        };
        Write(template, knownTo, (ChronicleSlots.Character, Scenario.Character(change.Character).Name), (ChronicleSlots.Company, by ?? ""));
    }
}
