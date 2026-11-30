using LotrTactics.Core.Anchors;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Items;
using LotrTactics.Core.Knowledge;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>An anchor that fired, and what came of its effects, in order, for the run to write after its own entry.</summary>
internal sealed record AnchorFiring(Anchor Anchor, IReadOnlyList<EffectOutcome> Outcomes);

/// <summary>Something that came of an anchor's effect, which the chronicle notes.</summary>
internal abstract record EffectOutcome;

/// <summary>
/// A character's state changed, and the company on the other side, named <paramref name="ByName"/> as it was before the
/// change, took the items in <paramref name="Taken"/> from them.
/// </summary>
internal sealed record StateChanged(StateChange Change, string? ByName, IReadOnlyList<ItemTransfer> Taken) : EffectOutcome;

/// <summary>A character's will failed, or they claimed an item, once the anchor's effects had applied (design §5).</summary>
internal sealed record WillFailed(WillFailure Failure) : EffectOutcome;

/// <summary>An item changed hands.</summary>
internal sealed record ItemPassed(ItemTransfer Transfer) : EffectOutcome;

/// <summary>An effect was skipped (<see cref="SkippedEffect"/>); <paramref name="SubjectName"/> names what it could not apply to.</summary>
internal sealed record Skipped(SkippedEffect Effect, string SubjectName) : EffectOutcome;

/// <summary>
/// Rolls a run's anchors (design §4, ADR-0001). Each tick, after the companies have moved, every anchor that has not
/// rolled yet is considered in the order the scenario lists them. One whose preconditions all hold rolls, once and for
/// all, and fires if its draw falls below its probability. A firing anchor applies its effects at once, in order, so an
/// anchor later in the list already sees them, and sees it as fired. An effect that can no longer apply, such as one on
/// a character who has been killed, is skipped (<see cref="Skipped"/>), and the others still apply. Once they have, the
/// wills as they stand are settled (<see cref="ItemEffects.SettleWills"/>), so a will an anchor spends fails that day,
/// and a holder of low will claims an item an anchor hands them at once.
/// </summary>
/// <remarks>
/// An anchor's draw is keyed by its id alone, not by the tick it rolls on (<see cref="Draw"/>), so for one seed an
/// anchor always meets the same draw, whenever its preconditions arise. Raising its probability can then only turn a
/// miss into a firing, never the other way round. Effects draw nothing.
/// </remarks>
internal sealed class AnchorEngine
{
    private static readonly RandomStream Stream = RandomStream.Named("anchor rolls");

    private readonly Scenario _scenario;
    private readonly KeyedRandom _random;
    private readonly FateAccount _fate;
    private readonly CharacterStates _states;
    private readonly ItemHolders _items;
    private readonly CharacterPools _pools;
    private readonly CharacterGoals _goals;
    private readonly List<FactionBeliefs> _beliefs;
    private readonly List<AnchorRoll> _rolls = [];
    private readonly Dictionary<string, AnchorRoll> _rolled = new(StringComparer.Ordinal);
    private readonly List<SkippedEffect> _skipped = [];

    /// <param name="fate">Fate's placements, which shift the probabilities anchors roll at.</param>
    /// <param name="states">
    /// The run's character states: only acting characters count as being at a place, and effects change them.
    /// </param>
    /// <param name="items">Who holds the run's items, which effects change.</param>
    /// <param name="pools">The run's pools, which effects change.</param>
    /// <param name="goals">The run's goals, which effects change.</param>
    /// <param name="beliefs">What each faction believes, in the scenario's faction order, which effects change.</param>
    public AnchorEngine(
        Scenario scenario,
        ulong seed,
        FateAccount fate,
        CharacterStates states,
        ItemHolders items,
        CharacterPools pools,
        CharacterGoals goals,
        List<FactionBeliefs> beliefs)
    {
        _scenario = scenario;
        _random = new KeyedRandom(seed);
        _fate = fate;
        _states = states;
        _items = items;
        _pools = pools;
        _goals = goals;
        _beliefs = beliefs;
    }

    /// <summary>Every roll so far, in the order they happened.</summary>
    public IReadOnlyList<AnchorRoll> Rolls => _rolls;

    /// <summary>Every effect skipped so far, in the order it happened.</summary>
    public IReadOnlyList<SkippedEffect> Skipped => _skipped;

    /// <summary>
    /// Rolls every anchor that is due on <paramref name="tick"/>, the day <paramref name="date"/>, and applies the effects
    /// of those that fire.
    /// </summary>
    /// <param name="companies">The companies as they stand at the end of the tick, which firing anchors change.</param>
    /// <param name="movements">What the companies did this tick.</param>
    /// <returns>The anchors that fired, in the order they fired, each with what came of its effects.</returns>
    public List<AnchorFiring> Roll(int tick, CalendarDate date, List<Company> companies, IReadOnlyList<Movement> movements)
    {
        var fired = new List<AnchorFiring>();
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
                var firing = new Firing(anchor, tick, date, companies, []);
                foreach (var effect in anchor.Effects)
                {
                    Apply(effect, firing);
                }

                firing.Outcomes.AddRange(
                    ItemEffects.SettleWills(_scenario, companies, _states, _pools, _items, tick).Select(f => new WillFailed(f)));

                fired.Add(new AnchorFiring(anchor, firing.Outcomes));
            }
        }

        return fired;
    }

    private bool HasFired(string anchor) => _rolled.TryGetValue(anchor, out var roll) && roll.Fired;

    /// <summary>The anchor's draw, uniform on [0, 1), keyed by its id with no tick, so it is the same whenever it rolls.</summary>
    private double Draw(Anchor anchor) =>
        _random.Uniform(new DrawKey(Stream, RandomStream.HashToUInt64(anchor.Id), Tick: 0, Index: 0));

    /// <summary>
    /// Applies <paramref name="effect"/> of the anchor firing, or skips it if it can no longer apply, adding what came of it
    /// to the firing's outcomes. Moving a character, joining or leaving a company, adjusting a pool or rewriting goals is
    /// skipped if a character it names has been killed. A planted belief has no entry but the anchor's own.
    /// </summary>
    private void Apply(AnchorEffect effect, Firing firing)
    {
        var companies = firing.Companies;
        switch (effect)
        {
            case MoveCharacter move when IsInACompany(move.Character, companies):
                CompanyChanges.Move(companies, move.Character, _scenario.Character(move.Character).Name, move.Place);
                break;
            case JoinCompany join when IsInACompany(join.Character, companies) && IsInACompany(join.CompanyOf, companies):
                CompanyChanges.Join(companies, join.Character, join.CompanyOf);
                break;
            case LeaveCompany leave when IsInACompany(leave.Character, companies):
                CompanyChanges.Leave(companies, leave.Character, _scenario.Character(leave.Character).Name);
                break;
            case MoveCharacter or JoinCompany or LeaveCompany:
                SkipForCharacter(effect, CharactersMoved(effect).First(c => !IsInACompany(c, companies)), firing);
                break;
            case ChangeState change:
                Apply(change, firing);
                break;
            case TransferItem transfer:
                Apply(transfer, firing);
                break;
            case AdjustPool adjust when _states.Of(adjust.Character) != CharacterState.Killed:
                _pools.Adjust(adjust.Character, adjust.Pool, adjust.By);
                break;
            case AdjustPool adjust:
                SkipForCharacter(adjust, adjust.Character, firing);
                break;
            case RewriteGoals rewrite when _states.Of(rewrite.Character) != CharacterState.Killed:
                _goals.Rewrite(rewrite.Character, rewrite.Goals);
                break;
            case RewriteGoals rewrite:
                SkipForCharacter(rewrite, rewrite.Character, firing);
                break;
            case PlantPositionBelief plant:
                Apply(plant, firing);
                break;
            case PlantHolderBelief plant:
                string? holder = plant.Holder ?? (_items.IsDestroyed(plant.Item) ? null : _items.HolderOf(plant.Item));
                if (holder is null)
                {
                    SkipForItem(plant, plant.Item, firing);
                    break;
                }

                Teach(plant.Faction, beliefs => beliefs.LearnHolder(plant.Item, new HolderBelief(holder, firing.Tick, firing.Date)));
                break;
            case DestroyItem destroy:
                if (IsHeldAsNamed(destroy.Item, destroy.Holder) && _items.Destroy(destroy.Item, firing.Tick, destroy.ByForce) is not null)
                {
                    break;
                }

                SkipForItem(destroy, destroy.Item, firing);
                break;
            default:
                throw new NotSupportedException($"A {effect.GetType().Name} cannot be applied yet.");
        }
    }

    /// <summary>
    /// Changes a character's state through the run's one path for it (<see cref="CharacterStates.Change"/>), and lets the
    /// company on the other side of a change to subdued or killed take what the character carried, as captors in an
    /// encounter do. Skipped if the states table forbids the change, or if the character whose company is to be on the
    /// other side no longer acts.
    /// </summary>
    private void Apply(ChangeState change, Firing firing)
    {
        var companies = firing.Companies;
        Company? by = null;
        if (change.ByCompanyOf is { } other)
        {
            by = _states.Acts(other) ? CompanyOf(other, companies) : null;
            if (by is null)
            {
                SkipForCharacter(change, change.Character, firing);
                return;
            }
        }
        else if (_states.Of(change.Character) == CharacterState.Subdued && change.To is CharacterState.Active or CharacterState.Corrupted)
        {
            by = CompanyOf(change.Character, companies);
        }

        if (_states.Change(change.Character, change.To, firing.Tick, companies, by?.Id, change.ForGood) is not { } changed)
        {
            SkipForCharacter(change, change.Character, firing);
            return;
        }

        var taken = _items.TakeFrom(changed, companies, _states, firing.Tick);
        firing.Outcomes.Add(new StateChanged(changed, by?.Name, taken));
    }

    /// <summary>
    /// Passes an item on: handed over by its holder, who refuses if they have claimed it, or taken by force (the run's two
    /// ways, <see cref="ItemHolders.HandOver"/> and <see cref="ItemHolders.Take"/>). Skipped if it does not pass, or if
    /// it is not held by the character the effect names or would go to a character who is killed.
    /// </summary>
    private void Apply(TransferItem transfer, Firing firing)
    {
        bool canPass = IsHeldAsNamed(transfer.Item, transfer.From) && _states.Of(transfer.To) != CharacterState.Killed;
        var passed = !canPass ? null
            : transfer.ByForce ? _items.Take(transfer.Item, transfer.To, firing.Tick)
            : _items.HandOver(transfer.Item, transfer.To, firing.Tick);
        if (passed is null)
        {
            SkipForItem(transfer, transfer.Item, firing);
            return;
        }

        firing.Outcomes.Add(new ItemPassed(passed));
    }

    /// <summary>
    /// Plants where characters are in a faction's beliefs: at the place the effect names, or with none, where each truly
    /// is, which a character who is killed is not, so that part is skipped.
    /// </summary>
    private void Apply(PlantPositionBelief plant, Firing firing)
    {
        foreach (string character in plant.Characters)
        {
            var position = plant.Place is { } place ? new AtPlace(place) : CompanyOf(character, firing.Companies)?.Position;
            if (position is null)
            {
                SkipForCharacter(plant, character, firing);
                continue;
            }

            Teach(plant.Faction, beliefs => beliefs.LearnPosition(character, new PositionBelief(position, firing.Tick, firing.Date)));
        }
    }

    private void Teach(string faction, Func<FactionBeliefs, FactionBeliefs> learn)
    {
        int i = _beliefs.FindIndex(b => string.Equals(b.Faction, faction, StringComparison.Ordinal));
        _beliefs[i] = learn(_beliefs[i]);
    }

    /// <summary>Whether <paramref name="item"/> still exists and, if <paramref name="holder"/> is given, they hold it.</summary>
    private bool IsHeldAsNamed(string item, string? holder) =>
        !_items.IsDestroyed(item) && (holder is null || string.Equals(_items.HolderOf(item), holder, StringComparison.Ordinal));

    private void SkipForCharacter(AnchorEffect effect, string character, Firing firing) =>
        Skip(effect, character, _scenario.Character(character).Name, firing);

    private void SkipForItem(AnchorEffect effect, string item, Firing firing) =>
        Skip(effect, item, _scenario.Item(item).Name, firing);

    private void Skip(AnchorEffect effect, string subject, string subjectName, Firing firing)
    {
        var skipped = new SkippedEffect(firing.Tick, firing.Anchor.Id, effect, subject);
        _skipped.Add(skipped);
        firing.Outcomes.Add(new Skipped(skipped, subjectName));
    }

    private static IEnumerable<string> CharactersMoved(AnchorEffect effect) =>
        effect switch
        {
            MoveCharacter move => [move.Character],
            JoinCompany join => [join.Character, join.CompanyOf],
            LeaveCompany leave => [leave.Character],
            _ => [],
        };

    /// <summary>Whether <paramref name="character"/> is in a company: everyone is, but the killed.</summary>
    private static bool IsInACompany(string character, List<Company> companies) => CompanyOf(character, companies) is not null;

    private static Company? CompanyOf(string character, List<Company> companies) =>
        companies.Find(c => c.Members.Contains(character, StringComparer.Ordinal));

    private bool Holds(AnchorPrecondition precondition, CalendarDate date, List<Company> companies, IReadOnlyList<Movement> movements) =>
        precondition switch
        {
            CharactersAtPlace at => at.Characters.All(c => Whereabouts.IsAt(c, at.Place, companies, movements, _states.Acts)),
            DateWindow window => (window.From is not { } from || date >= from) && (window.To is not { } to || date <= to),
            AnchorFired fired => HasFired(fired.Anchor),
            AnchorNotFired notFired => !HasFired(notFired.Anchor),
            _ => throw new NotSupportedException($"A {precondition.GetType().Name} cannot be checked yet."),
        };

    /// <summary>An anchor firing on <paramref name="Tick"/>, applying its effects to the run.</summary>
    /// <param name="Outcomes">What has come of its effects so far, in order.</param>
    private sealed record Firing(Anchor Anchor, int Tick, CalendarDate Date, List<Company> Companies, List<EffectOutcome> Outcomes);
}
