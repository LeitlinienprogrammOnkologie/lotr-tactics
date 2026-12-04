using LotrTactics.Core.Anchors;
using LotrTactics.Core.Armies;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Beliefs;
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

/// <summary>A character's will failed, they claimed an item or they gave up, once the anchor's effects had applied (design §5).</summary>
internal sealed record PoolFailed(PoolFailure Failure) : EffectOutcome;

/// <summary>An item changed hands.</summary>
internal sealed record ItemPassed(ItemTransfer Transfer) : EffectOutcome;

/// <summary>An army an anchor added appeared at its place.</summary>
internal sealed record ArmyAdded(Army Army) : EffectOutcome;

/// <summary>An army an anchor removed left the run.</summary>
internal sealed record ArmyRemoved(Army Army) : EffectOutcome;

/// <summary>A faction changed side, its disposition shifted.</summary>
internal sealed record SideChanged(SideChange Change) : EffectOutcome;

/// <summary>Two sides became hostile to each other, or made peace.</summary>
internal sealed record HostilityChanged(HostilityChange Change) : EffectOutcome;

/// <summary>An effect was skipped (<see cref="SkippedEffect"/>); <paramref name="SubjectName"/> names what it could not apply to.</summary>
internal sealed record Skipped(SkippedEffect Effect, string SubjectName) : EffectOutcome;

/// <summary>
/// Rolls a run's anchors (design §4, ADR-0001). At the end of each day, every anchor that has not rolled yet is
/// considered, in the order the scenario lists them. Before that, whenever a company stands at a place about to choose
/// its way, at the start of the day or on coming to a place with time left to travel on, the anchors that need one of
/// its members at that place are considered, so they take effect while the company is there, before it travels on.
/// Each anchor is considered against the run as it stands then. One whose preconditions all hold rolls, once and for
/// all, and fires if its draw falls below its probability. A firing anchor applies its effects at once, in order, so an
/// anchor later in the list already sees them, and sees it as fired. An effect that can no longer apply, such as one on
/// a character who has been killed, is skipped (<see cref="Skipped"/>), and the others still apply. Once they have, the
/// pools as they stand are settled (<see cref="ItemEffects.SettlePools"/>), so a will an anchor spends fails that day, a
/// character whose hope it spends gives up, and a holder of low will claims an item an anchor hands them at once. An item
/// it destroys brings down those bound to it there and then (<see cref="BoundToItems"/>), and one it brings back to its
/// maker is settled just before the pools (<see cref="ReturnedItems"/>).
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
    private readonly FateAccount _fate;
    private readonly List<AnchorRoll> _rolls = [];
    private readonly Dictionary<string, AnchorRoll> _rolled = new(StringComparer.Ordinal);
    private readonly List<SkippedEffect> _skipped = [];
    private readonly PendingAnchors _pending;

    /// <param name="fate">Fate's placements, which shift the probabilities anchors roll at.</param>
    public AnchorEngine(Scenario scenario, FateAccount fate)
    {
        _scenario = scenario;
        _fate = fate;
        _pending = new PendingAnchors(scenario.Anchors, _rolled.ContainsKey);
    }

    /// <summary>Every roll so far, in the order they happened.</summary>
    public IReadOnlyList<AnchorRoll> Rolls => _rolls;

    /// <summary>Every effect skipped so far, in the order it happened.</summary>
    public IReadOnlyList<SkippedEffect> Skipped => _skipped;

    /// <summary>
    /// Whether an anchor that has yet to roll needs a member of <paramref name="company"/> at the place it stands at, whatever
    /// else it waits for. Once none does, none ever will while the company stays as it is.
    /// </summary>
    public bool MayNeedOneOf(Company company) => _pending.MayNeedOneOf(company);

    /// <summary>
    /// Rolls every anchor that is due now, on the tick of <paramref name="context"/> with the companies where they stand,
    /// and applies the effects of those that fire to the run's companies, states, items, pools, goals, beliefs and armies.
    /// </summary>
    /// <param name="standing">
    /// A company standing at a place about to choose its way, or null at the end of the day. Given one, only the anchors
    /// that need one of its members at that place are due.
    /// </param>
    /// <returns>The anchors that fired, in the order they fired, each with what came of its effects.</returns>
    public IReadOnlyList<AnchorFiring> Roll(TickContext context, Company? standing = null)
    {
        List<AnchorFiring>? fired = null;
        foreach (var (anchor, _, _, _) in standing is null ? _pending.OpenOn(context.Date) : _pending.NeedingOneOf(standing, context.Date))
        {
            context.Work.ConsideredAnchor();
            if (!Hold(anchor.Preconditions, context))
            {
                continue;
            }

            double probability = _fate.ProbabilityOf(anchor, context.Tick);
            var roll = new AnchorRoll(anchor.Id, context.Tick, probability, Fired: Draw(anchor, context.Random) < probability);
            _rolls.Add(roll);
            _rolled.Add(anchor.Id, roll);
            _fate.Rolled(anchor.Id, context.Tick);
            if (roll.Fired)
            {
                var firing = new Firing(anchor, context, []);
                foreach (var effect in anchor.Effects)
                {
                    Apply(effect, firing);
                }

                firing.Outcomes.AddRange(ReturnedItems.Settle(context));
                firing.Outcomes.AddRange(ItemEffects.SettlePools(context).Select(f => new PoolFailed(f)));

                (fired ??= []).Add(new AnchorFiring(anchor, firing.Outcomes));
            }
        }

        return fired ?? (IReadOnlyList<AnchorFiring>)[];
    }

    /// <summary>
    /// Whether all of <paramref name="preconditions"/> hold now, with the run as <paramref name="context"/> has it: what an
    /// anchor needs to roll, and a verdict condition to decide the war (design §10).
    /// </summary>
    public bool Hold(IReadOnlyList<AnchorPrecondition> preconditions, TickContext context)
    {
        for (int i = 0; i < preconditions.Count; i++)
        {
            if (!Holds(preconditions[i], context))
            {
                return false;
            }
        }

        return true;
    }

    private bool HasFired(string anchor) => _rolled.TryGetValue(anchor, out var roll) && roll.Fired;

    /// <summary>The anchor's draw, uniform on [0, 1), keyed by its id with no tick, so it is the same whenever it rolls.</summary>
    private static double Draw(Anchor anchor, KeyedRandom random) =>
        random.Uniform(new DrawKey(Stream, random.KeyOf(anchor.Id), Tick: 0, Index: 0));

    /// <summary>
    /// Applies <paramref name="effect"/> of the anchor firing, or skips it if it can no longer apply, adding what came of it
    /// to the firing's outcomes. Moving a character, joining or leaving a company, adjusting a pool or rewriting goals is
    /// skipped if a character it names has been killed, and removing, adjusting or rewriting the goals of an army if it is
    /// not in the run, and a change of hostility if it already holds. A planted belief, an adjusted army and an army's
    /// rewritten goals have no entry but the anchor's own.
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
                SkipForCharacter(effect, effect.Involved.First(c => !IsInACompany(c, companies)), firing);
                break;
            case ChangeState { To: CharacterState.Active } change when firing.States.DominatorOf(change.Character) is not null:
                firing.Outcomes.Add(new DominationEnded(Domination.Free(change.Character, firing.Tick, companies, firing.States)));
                break;
            case ChangeState change:
                Apply(change, firing);
                break;
            case TransferItem transfer:
                Apply(transfer, firing);
                break;
            case AdjustPool adjust when firing.States.Of(adjust.Character) != CharacterState.Killed:
                firing.Context.Pools.Adjust(adjust.Character, adjust.Pool, adjust.By, adjust.CorruptsTo);
                break;
            case AdjustPool adjust:
                SkipForCharacter(adjust, adjust.Character, firing);
                break;
            case RewriteGoals rewrite when firing.States.Of(rewrite.Character) != CharacterState.Killed:
                firing.Context.Goals.Rewrite(rewrite.Character, rewrite.Goals);
                break;
            case RewriteGoals rewrite:
                SkipForCharacter(rewrite, rewrite.Character, firing);
                break;
            case PlantPositionBelief plant:
                Apply(plant, firing);
                break;
            case PlantHolderBelief plant:
                string? holder = plant.Holder ?? (firing.Items.IsDestroyed(plant.Item) ? null : firing.Items.HolderOf(plant.Item));
                if (holder is null)
                {
                    SkipForItem(plant, plant.Item, firing);
                    break;
                }

                firing.Beliefs.Teach(plant.Faction, beliefs => beliefs.LearnHolder(plant.Item, new HolderBelief(holder, firing.Tick, firing.Date)));
                break;
            case DestroyItem destroy:
                if (IsHeldAsNamed(destroy.Item, destroy.Holder, firing.Items)
                    && firing.Items.Destroy(destroy.Item, firing.Tick, destroy.ByForce, companies) is not null)
                {
                    TellTheHunters(destroy.Item, firing);
                    firing.Outcomes.AddRange(BoundToItems.Fall(destroy.Item, firing.Context));
                    break;
                }

                SkipForItem(destroy, destroy.Item, firing);
                break;
            case AddArmy add:
                var added = ArmyLeaders.Joining(add.Army, companies, firing.States);
                firing.Armies.Add(added);
                firing.Outcomes.Add(new ArmyAdded(added));
                break;
            case RemoveArmy remove when IndexOfArmy(remove.Army, firing) is >= 0 and int gone:
                firing.Outcomes.Add(new ArmyRemoved(firing.Armies[gone]));
                firing.Armies.RemoveAt(gone);
                break;
            case AdjustArmy adjust when IndexOfArmy(adjust.Army, firing) is >= 0 and int i:
                firing.Armies[i] = firing.Armies[i].Adjust(adjust.StrengthBy, adjust.MoraleBy);
                break;
            case RewriteArmyGoals rewrite when IndexOfArmy(rewrite.Army, firing) is >= 0 and int r:
                firing.Armies[r] = firing.Armies[r] with { Goals = rewrite.Goals };
                break;
            case ArmyEffect onArmy:
                SkipForArmy(onArmy, onArmy.Army, firing);
                break;
            case ShiftDisposition shift when firing.Context.Dispositions.IsFixed(shift.Faction):
                Skip(shift, shift.Faction, _scenario.Faction(shift.Faction).Name, firing);
                break;
            case ShiftDisposition shift:
                if (firing.Context.Dispositions.Shift(shift.Faction, firing.Context.Dispositions.Toward(shift.Side, shift.By), firing.Tick) is { } sideChange)
                {
                    firing.Outcomes.Add(new SideChanged(sideChange));
                }

                break;
            case SetHostility set:
                if (firing.Context.Dispositions.SetHostility(set.First, set.Second, set.Hostile, firing.Tick) is { } hostilityChange)
                {
                    firing.Outcomes.Add(new HostilityChanged(hostilityChange));
                    break;
                }

                Skip(set, $"{set.First.Id},{set.Second.Id}", $"{set.First.Name} and {set.Second.Name}", firing);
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
            by = firing.States.Acts(other) ? companies.CompanyOf(other) : null;
            if (by is null)
            {
                SkipForCharacter(change, change.Character, firing);
                return;
            }
        }
        else if (firing.States.Of(change.Character) == CharacterState.Subdued && change.To is CharacterState.Active or CharacterState.Corrupted)
        {
            by = companies.CompanyOf(change.Character);
        }

        var companions = companies.CompanyOf(change.Character)?.Members ?? [];
        if (firing.States.Change(change.Character, change.To, firing.Tick, companies, by?.Id, change.Permanent, change.Side) is not { } changed)
        {
            SkipForCharacter(change, change.Character, firing);
            return;
        }

        var taken = firing.Items.TakeFrom(changed, companions, companies, firing.States, firing.Tick);
        firing.Outcomes.Add(new StateChanged(changed, by?.Name, taken));
    }

    /// <summary>
    /// Passes an item on: handed over by its holder, who refuses if they have claimed it, or taken by force (the run's two
    /// ways, <see cref="ItemHolders.HandOver"/> and <see cref="ItemHolders.Take"/>). Skipped if it does not pass, or if
    /// it is not held by the character the effect names or would go to a character who is killed.
    /// </summary>
    private void Apply(TransferItem transfer, Firing firing)
    {
        bool canPass = IsHeldAsNamed(transfer.Item, transfer.From, firing.Items) && firing.States.Of(transfer.To) != CharacterState.Killed;
        var passed = !canPass ? null
            : transfer.ByForce ? firing.Items.Take(transfer.Item, transfer.To, firing.Tick)
            : firing.Items.HandOver(transfer.Item, transfer.To, firing.Tick);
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
            var position = plant.Place is { } place ? new AtPlace(place) : firing.Companies.CompanyOf(character)?.Position;
            if (position is null)
            {
                SkipForCharacter(plant, character, firing);
                continue;
            }

            firing.Beliefs.Teach(plant.Faction, beliefs => beliefs.LearnPosition(character, new PositionBelief(position, firing.Tick, firing.Date)));
        }
    }

    /// <summary>
    /// Every faction hunting <paramref name="item"/>, whose members' goals include a hunt for it, learns that it has been
    /// destroyed, so their hunt is over.
    /// </summary>
    private void TellTheHunters(string item, Firing firing)
    {
        foreach (var faction in _scenario.Factions)
        {
            if (faction.Members.Any(m => firing.Context.Goals.Of(m).OfType<HuntItemGoal>().Any(h => string.Equals(h.Item, item, StringComparison.Ordinal))))
            {
                firing.Beliefs.Teach(faction.Id, beliefs => beliefs.LearnDestroyed(item));
            }
        }
    }

    /// <summary>Whether <paramref name="item"/> still exists and, if <paramref name="holder"/> is given, they hold it.</summary>
    private static bool IsHeldAsNamed(string item, string? holder, ItemHolders items) =>
        holder is null ? !items.IsDestroyed(item) : items.IsHeldBy(item, holder);

    private void SkipForCharacter(AnchorEffect effect, string character, Firing firing) =>
        Skip(effect, character, _scenario.Character(character).Name, firing);

    private void SkipForItem(AnchorEffect effect, string item, Firing firing) =>
        Skip(effect, item, _scenario.Item(item).Name, firing);

    /// <summary>Where the army <paramref name="army"/> stands among the run's armies, or -1 if it is not in the run.</summary>
    private static int IndexOfArmy(string army, Firing firing) =>
        firing.Armies.IndexWithId(army);

    private void SkipForArmy(AnchorEffect effect, string army, Firing firing) =>
        Skip(effect, army, _scenario.FieldedArmy(army).Name, firing);

    private void Skip(AnchorEffect effect, string subject, string subjectName, Firing firing)
    {
        var skipped = new SkippedEffect(firing.Tick, firing.Anchor.Id, effect, subject);
        _skipped.Add(skipped);
        firing.Outcomes.Add(new Skipped(skipped, subjectName));
    }

    /// <summary>Whether <paramref name="character"/> is in a company: everyone is, but the killed.</summary>
    private static bool IsInACompany(string character, CompanyList companies) => companies.CompanyOf(character) is not null;

    private bool Holds(AnchorPrecondition precondition, TickContext context) =>
        precondition switch
        {
            CharactersAtPlace at => AreAt(at, context),
            DateWindow window => (window.From is not { } from || context.Date >= from) && (window.To is not { } to || context.Date <= to),
            AnchorFired fired => HasFired(fired.Anchor),
            AnchorNotFired notFired => !HasFired(notFired.Anchor),
            BattleAt battle => context.Battles.IsFoughtAt(battle.Place, context.Tick),
            PlaceOwned owned => context.Owners.Pass(owned.Owner),
            ArmyAt army => Stands(army, context.Armies),
            FactionOnSide onSide => context.Dispositions.SideOf(onSide.Faction) == onSide.Side,
            SidesHostile hostile => context.Dispositions.AreHostile(hostile.First, hostile.Second) == hostile.Hostile,
            ItemDestroyed destroyed => context.Items.IsDestroyed(destroyed.Item) == destroyed.Destroyed,
            ItemHeldBy held => context.Items.IsHeldBy(held.Item, held.Character) == held.Held,
            ItemHeldOnSide held => context.Items.IsHeldOn(held.Item, held.Side, context.States) == held.Held,
            _ => throw new NotSupportedException($"A {precondition.GetType().Name} cannot be checked yet."),
        };

    private static bool Stands(ArmyAt wanted, ArmyList armies) =>
        armies.IndexWithId(wanted.Army) is var i and >= 0 && armies[i].Position is AtPlace at && string.Equals(at.Place, wanted.Place, StringComparison.Ordinal);

    private static bool AreAt(CharactersAtPlace wanted, TickContext context)
    {
        for (int i = 0; i < wanted.Characters.Count; i++)
        {
            if (!Whereabouts.IsAt(wanted.Characters[i], wanted.Place, context.Companies, context.States.Acts))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>An anchor firing on the tick of <paramref name="Context"/>, applying its effects to the run.</summary>
    /// <param name="Outcomes">What has come of its effects so far, in order.</param>
    private sealed record Firing(Anchor Anchor, TickContext Context, List<EffectOutcome> Outcomes)
    {
        public int Tick => Context.Tick;

        public CalendarDate Date => Context.Date;

        public CompanyList Companies => Context.Companies;

        public CharacterStates States => Context.States;

        public ItemHolders Items => Context.Items;

        public BeliefList Beliefs => Context.Beliefs;

        public ArmyList Armies => Context.Armies;
    }
}
