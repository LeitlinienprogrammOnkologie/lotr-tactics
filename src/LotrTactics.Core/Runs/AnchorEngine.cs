using LotrTactics.Core.Anchors;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// Rolls a run's anchors (design §4, ADR-0001). Each tick, after the companies have moved, every anchor that has not
/// rolled yet is considered in the order the scenario lists them. One whose preconditions all hold rolls, once and for
/// all, and fires if its draw falls below its probability. A firing anchor applies its effects at once, so an anchor
/// later in the list already sees them, and sees it as fired.
/// </summary>
/// <remarks>
/// An anchor's draw is keyed by its id alone, not by the tick it rolls on (<see cref="Draw"/>), so for one seed an
/// anchor always meets the same draw, whenever its preconditions arise. Raising its probability can then only turn a
/// miss into a firing, never the other way round.
/// </remarks>
internal sealed class AnchorEngine
{
    private static readonly RandomStream Stream = RandomStream.Named("anchor rolls");

    private readonly Scenario _scenario;
    private readonly KeyedRandom _random;
    private readonly FateAccount _fate;
    private readonly CharacterStates _states;
    private readonly List<AnchorRoll> _rolls = [];
    private readonly Dictionary<string, AnchorRoll> _rolled = new(StringComparer.Ordinal);

    /// <param name="fate">Fate's placements, which shift the probabilities anchors roll at.</param>
    /// <param name="states">The run's character states: only active characters count as being at a place.</param>
    public AnchorEngine(Scenario scenario, ulong seed, FateAccount fate, CharacterStates states)
    {
        _scenario = scenario;
        _random = new KeyedRandom(seed);
        _fate = fate;
        _states = states;
    }

    /// <summary>Every roll so far, in the order they happened.</summary>
    public IReadOnlyList<AnchorRoll> Rolls => _rolls;

    /// <summary>
    /// Rolls every anchor that is due on <paramref name="tick"/>, the day <paramref name="date"/>, and applies the effects
    /// of those that fire.
    /// </summary>
    /// <param name="companies">The companies as they stand at the end of the tick, which firing anchors change.</param>
    /// <param name="movements">What the companies did this tick.</param>
    /// <returns>The anchors that fired, in the order they fired.</returns>
    public List<Anchor> Roll(int tick, CalendarDate date, List<Company> companies, IReadOnlyList<Movement> movements)
    {
        var fired = new List<Anchor>();
        foreach (var anchor in _scenario.Anchors)
        {
            if (_rolled.ContainsKey(anchor.Id) || !anchor.Preconditions.All(p => Holds(p, date, companies, movements)))
            {
                continue;
            }

            double probability = _fate.ProbabilityOf(anchor);
            var roll = new AnchorRoll(anchor.Id, tick, probability, Fired: Draw(anchor) < probability);
            _rolls.Add(roll);
            _rolled.Add(anchor.Id, roll);
            _fate.Rolled(anchor.Id, tick);
            if (roll.Fired)
            {
                fired.Add(anchor);
                foreach (var effect in anchor.Effects)
                {
                    Apply(effect, companies);
                }
            }
        }

        return fired;
    }

    private bool HasFired(string anchor) => _rolled.TryGetValue(anchor, out var roll) && roll.Fired;

    /// <summary>The anchor's draw, uniform on [0, 1), keyed by its id with no tick, so it is the same whenever it rolls.</summary>
    private double Draw(Anchor anchor) =>
        _random.Uniform(new DrawKey(Stream, RandomStream.HashToUInt64(anchor.Id), Tick: 0, Index: 0));

    private void Apply(AnchorEffect effect, List<Company> companies)
    {
        switch (effect)
        {
            case MoveCharacter move:
                CompanyChanges.Move(companies, move.Character, _scenario.Character(move.Character).Name, move.Place);
                break;
            case JoinCompany join:
                CompanyChanges.Join(companies, join.Character, join.CompanyOf);
                break;
            case LeaveCompany leave:
                CompanyChanges.Leave(companies, leave.Character, _scenario.Character(leave.Character).Name);
                break;
            default:
                throw new NotSupportedException($"A {effect.GetType().Name} cannot be applied yet.");
        }
    }

    private bool Holds(AnchorPrecondition precondition, CalendarDate date, List<Company> companies, IReadOnlyList<Movement> movements) =>
        precondition switch
        {
            CharactersAtPlace at => at.Characters.All(c => Whereabouts.IsAt(c, at.Place, companies, movements, _states.Acts)),
            DateWindow window => (window.From is not { } from || date >= from) && (window.To is not { } to || date <= to),
            AnchorFired fired => HasFired(fired.Anchor),
            AnchorNotFired notFired => !HasFired(notFired.Anchor),
            _ => throw new NotSupportedException($"A {precondition.GetType().Name} cannot be checked yet."),
        };
}
